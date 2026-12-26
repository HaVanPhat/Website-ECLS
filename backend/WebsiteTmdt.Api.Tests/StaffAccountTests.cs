using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test tài khoản nhân viên qua API thật: tạo, khóa, mở khóa, đưa khách lên, gỡ quyền,
// và khóa hay đổi vai trò thì vé cũ hết dùng được.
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

        Assert.True(await IsInAnnouncementChannelAsync(staff.Id));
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

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "lock"));

        Assert.True((await GetListAsync(admin)).Single(s => s.Id == staff.Id).IsLocked);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(staff.Email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "unlock"));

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
    public async Task LockAndDemote_WhenTargetIsAnAdmin_Return409()
    {
        var admin = await CreateAdminAsync();
        // Danh sách có cả chính quản trị viên đang đăng nhập.
        var adminIds = (await GetListAsync(admin)).Where(s => s.IsAdmin).Select(s => s.Id).ToList();
        Assert.NotEmpty(adminIds);

        foreach (var id in adminIds)
        {
            Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(admin, id, "lock"));
            Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(admin, id, "demote"));
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/staff")).StatusCode);
    }

    [Fact]
    public async Task Lock_WhenTargetIsNotStaff_Returns404()
    {
        var admin = await CreateAdminAsync();
        var customerId = await _database.AddUserAsync();

        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(admin, customerId, "lock"));
        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(admin, int.MaxValue, "lock"));
    }

    [Fact]
    public async Task Promote_ChangesRoleAndRequiresNewLogin()
    {
        var admin = await CreateAdminAsync();
        var (id, email) = await AddCustomerAsync(Password);
        var customer = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/api/orders")).StatusCode);

        Assert.True(Assert.Single(await FindCandidatesAsync(admin, email)).HasPassword);
        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, id)).StatusCode);

        // Vé cũ còn ghi vai trò khách nên bị từ chối, vé mới thì vào được trang quản trị.
        Assert.Equal(HttpStatusCode.Unauthorized, (await customer.GetAsync("/api/orders")).StatusCode);
        var staff = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/orders")).StatusCode);

        Assert.Contains(await GetListAsync(admin), s => s.Id == id);
        Assert.Empty(await FindCandidatesAsync(admin, email));
        Assert.True(await IsInAnnouncementChannelAsync(id));
    }

    // Đã có mật khẩu thì quản trị viên không đổi được qua đường này.
    [Fact]
    public async Task Promote_KeepsExistingPassword()
    {
        var admin = await CreateAdminAsync();
        var (id, email) = await AddCustomerAsync(Password);

        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, id, "mat-khau-khac")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(email, "mat-khau-khac")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(email, Password)).StatusCode);
    }

    // Tài khoản tạo bằng Google không có mật khẩu, mà nhân viên chỉ đăng nhập bằng mật khẩu.
    [Fact]
    public async Task Promote_WhenAccountHasNoPassword_RequiresOne()
    {
        var admin = await CreateAdminAsync();
        var (id, email) = await AddCustomerAsync(password: null);
        Assert.False(Assert.Single(await FindCandidatesAsync(admin, email)).HasPassword);

        Assert.Equal(HttpStatusCode.Conflict, (await PromoteAsync(admin, id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PromoteAsync(admin, id, "ngan")).StatusCode);
        // Hai lần trên không được đổi vai trò.
        Assert.Single(await FindCandidatesAsync(admin, email));

        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, id, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(email, Password)).StatusCode);
    }

    [Fact]
    public async Task Promote_WhenTargetIsNotCustomer_Returns404()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);

        Assert.Equal(HttpStatusCode.NotFound, (await PromoteAsync(admin, staff.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PromoteAsync(admin, int.MaxValue)).StatusCode);
    }

    [Fact]
    public async Task Demote_TurnsStaffIntoCustomerAndRequiresNewLogin()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        var client = await LoginAsync(staff.Email);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/orders")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "demote"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
        var customer = await LoginAsync(staff.Email);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/api/orders")).StatusCode);

        Assert.DoesNotContain(await GetListAsync(admin), s => s.Id == staff.Id);
        Assert.False(await IsInAnnouncementChannelAsync(staff.Id));

        // Gỡ nhầm thì đưa lên lại được.
        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, staff.Id)).StatusCode);
        Assert.True(await IsInAnnouncementChannelAsync(staff.Id));
    }

    [Fact]
    public async Task Demote_WhenLocked_Returns409UntilUnlocked()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        await ChangeAsync(admin, staff.Id, "lock");

        Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(admin, staff.Id, "demote"));

        await ChangeAsync(admin, staff.Id, "unlock");
        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "demote"));
    }

    [Fact]
    public async Task Candidates_WithoutKeyword_Returns400()
    {
        var admin = await CreateAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/admin/staff/candidates?search=")).StatusCode);
    }

    [Fact]
    public async Task Candidates_IgnoreAccentsAndDoNotContainStaff()
    {
        var admin = await CreateAdminAsync();
        var (id, _) = await AddCustomerAsync(Password, "Đặng Thị Ngọc Ánh");
        var staff = await CreateStaffAsync(admin);

        Assert.Contains(await FindCandidatesAsync(admin, "thi ngoc anh"), c => c.Id == id);
        Assert.Empty(await FindCandidatesAsync(admin, staff.Email));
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

    // password là null thì giống tài khoản tạo bằng Google: không có mật khẩu.
    private async Task<(int Id, string Email)> AddCustomerAsync(string? password, string fullName = "Khách test")
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = NewEmail();
        var user = new AppUser { FullName = fullName, Email = email, UserName = email };
        var created = password == null
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, password);
        Assert.True(created.Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, AppRoles.Customer)).Succeeded);
        return (user.Id, email);
    }

    private static async Task<List<StaffCandidateDto>> FindCandidatesAsync(HttpClient admin, string search)
    {
        return (await admin.GetFromJsonAsync<List<StaffCandidateDto>>(
            $"/api/admin/staff/candidates?search={Uri.EscapeDataString(search)}"))!;
    }

    private static Task<HttpResponseMessage> PromoteAsync(HttpClient admin, int id, string? password = null)
    {
        return admin.PostAsJsonAsync(
            $"/api/admin/staff/{id}/promote", new PromoteStaffRequest { Password = password });
    }

    private async Task<bool> IsInAnnouncementChannelAsync(int userId)
    {
        await using var db = _database.CreateContext();
        return await db.ConversationMembers.AnyAsync(m =>
            m.UserId == userId && m.Conversation.Type == ConversationType.Announcement);
    }

    // action là "lock", "unlock" hoặc "demote".
    private static async Task<HttpStatusCode> ChangeAsync(HttpClient admin, int id, string action)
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
