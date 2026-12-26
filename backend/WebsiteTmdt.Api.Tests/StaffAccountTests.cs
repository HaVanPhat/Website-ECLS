using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test tài khoản nhân viên qua API thật: tạo, khóa, mở khóa, và khóa thì vé cũ hết dùng được.
[Collection(nameof(DatabaseCollection))]
public class StaffAccountTests : IClassFixture<ApiFactory>
{
    private const string Password = "mat-khau-test";

    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public StaffAccountTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    [Fact]
    public async Task Create_AddsStaffWhoCanLoginAndIsInAnnouncementChannel()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);

        var client = await LoginAsync(staff.Email);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/staff")).StatusCode);

        var listed = Assert.Single(await GetListAsync(admin), s => s.Id == staff.Id);
        Assert.False(listed.IsAdmin);
        Assert.False(listed.IsLocked);

        await using var db = _database.CreateContext();
        Assert.True(await db.ConversationMembers.AnyAsync(m =>
            m.UserId == staff.Id && m.Conversation.Type == ConversationType.Announcement));
    }

    [Fact]
    public async Task Create_WhenEmailIsUsed_Returns409()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);

        Assert.Equal(HttpStatusCode.Conflict, (await SendCreateAsync(admin, staff.Email.ToUpper())).StatusCode);
    }

    [Fact]
    public async Task Create_WhenPasswordIsShort_Returns400()
    {
        var admin = await CreateAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await SendCreateAsync(admin, NewEmail(), "ngan")).StatusCode);
    }

    [Fact]
    public async Task List_DoesNotContainCustomers()
    {
        var customerEmail = NewEmail();
        var register = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { FullName = "Khách test", Email = customerEmail, Password = Password });
        register.EnsureSuccessStatusCode();

        Assert.DoesNotContain(await GetListAsync(await CreateAdminAsync()), s => s.Email == customerEmail);
    }

    [Fact]
    public async Task Lock_StopsOldTokenAndNewLoginUntilUnlocked()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        var client = await LoginAsync(staff.Email);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/orders")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await SetLockedAsync(admin, staff.Id, "lock"));

        Assert.True((await GetListAsync(admin)).Single(s => s.Id == staff.Id).IsLocked);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(staff.Email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await SetLockedAsync(admin, staff.Id, "unlock"));

        Assert.False((await GetListAsync(admin)).Single(s => s.Id == staff.Id).IsLocked);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(staff.Email, Password)).StatusCode);
    }

    // Nếu không, ai biết email của nhân viên cũng làm nhân viên đó bị thoát ra được.
    [Fact]
    public async Task WrongPasswords_DoNotStopOldTokenAndAreNotShownAsLocked()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        var client = await LoginAsync(staff.Email);

        for (var i = 0; i < 5; i++)
        {
            await SendLoginAsync(staff.Email, "sai-mat-khau");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(staff.Email, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.False((await GetListAsync(admin)).Single(s => s.Id == staff.Id).IsLocked);
    }

    [Fact]
    public async Task Lock_WhenTargetIsAnAdmin_Returns409()
    {
        var admin = await CreateAdminAsync();
        // Danh sách có cả chính quản trị viên đang đăng nhập.
        var adminIds = (await GetListAsync(admin)).Where(s => s.IsAdmin).Select(s => s.Id).ToList();
        Assert.NotEmpty(adminIds);

        foreach (var id in adminIds)
        {
            Assert.Equal(HttpStatusCode.Conflict, await SetLockedAsync(admin, id, "lock"));
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/staff")).StatusCode);
    }

    [Fact]
    public async Task Lock_WhenTargetIsNotStaff_Returns404()
    {
        var admin = await CreateAdminAsync();
        var customerId = await _database.AddUserAsync();

        Assert.Equal(HttpStatusCode.NotFound, await SetLockedAsync(admin, customerId, "lock"));
        Assert.Equal(HttpStatusCode.NotFound, await SetLockedAsync(admin, int.MaxValue, "lock"));
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private Task<HttpClient> CreateAdminAsync()
    {
        return _factory.CreateClientWithRolesAsync(AppRoles.Staff, AppRoles.Admin);
    }

    private static Task<HttpResponseMessage> SendCreateAsync(HttpClient admin, string email, string password = Password)
    {
        return admin.PostAsJsonAsync("/api/admin/staff",
            new CreateStaffRequest { FullName = "Nhân viên test", Email = email, Password = password });
    }

    private static async Task<StaffAccountDto> CreateStaffAsync(HttpClient admin)
    {
        var response = await SendCreateAsync(admin, NewEmail());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StaffAccountDto>())!;
    }

    private static async Task<List<StaffAccountDto>> GetListAsync(HttpClient admin)
    {
        return (await admin.GetFromJsonAsync<List<StaffAccountDto>>("/api/admin/staff"))!;
    }

    // action là "lock" hoặc "unlock".
    private static async Task<HttpStatusCode> SetLockedAsync(HttpClient admin, int id, string action)
    {
        return (await admin.PostAsync($"/api/admin/staff/{id}/{action}", null)).StatusCode;
    }

    private Task<HttpResponseMessage> SendLoginAsync(string email, string password)
    {
        return _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = password });
    }

    private async Task<HttpClient> LoginAsync(string email)
    {
        var response = await SendLoginAsync(email, Password);
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }
}
