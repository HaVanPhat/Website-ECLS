using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test quản lý tài khoản qua API thật: danh sách và bộ lọc, tạo, khóa, mở khóa, đưa khách lên, gỡ quyền,
// và khóa hay đổi vai trò thì vé cũ hết dùng được.
[Collection(nameof(DatabaseCollection))]
public class AccountManagementTests : IClassFixture<ApiFactory>
{
    private const string Password = "mat-khau-test";

    // API trả vai trò và trạng thái bằng chữ, nên test cũng phải đọc bằng chữ.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public AccountManagementTests(TestDatabase database, ApiFactory factory)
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
        // Xem được danh sách tài khoản nhưng không tạo được tài khoản mới.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/accounts")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendCreateAsync(client, NewEmail())).StatusCode);

        var listed = await GetAccountAsync(admin, staff.Email);
        Assert.Equal(AccountRole.Staff, listed.Role);
        Assert.Equal(AccountStatus.Active, listed.Status);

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
    public async Task List_FiltersByRoleStatusAndSearchTogether()
    {
        var admin = await CreateAdminAsync();
        // Tên riêng của test này, để tài khoản của test khác không lẫn vào kết quả.
        var name = $"Ánh {Guid.NewGuid():N}";
        var (customerId, _) = await AddUserAsync(name, Password, AppRoles.Customer);
        var (lockedId, _) = await AddUserAsync(name, Password, AppRoles.Customer);
        var (staffId, _) = await AddUserAsync(name, Password, AppRoles.Staff);
        var (adminId, _) = await AddUserAsync(name, Password, AppRoles.Staff, AppRoles.Admin);
        await ChangeAsync(admin, lockedId, "lock");

        // Tìm không dấu, mới nhất ở trên.
        var search = $"search={Uri.EscapeDataString(name.Replace("Ánh", "anh"))}";
        Assert.Equal([adminId, staffId, lockedId, customerId], await GetIdsAsync(admin, search));
        Assert.Equal([adminId], await GetIdsAsync(admin, search + "&role=Admin"));
        Assert.Equal([staffId], await GetIdsAsync(admin, search + "&role=Staff"));
        Assert.Equal([lockedId, customerId], await GetIdsAsync(admin, search + "&role=Customer"));
        Assert.Equal([lockedId], await GetIdsAsync(admin, search + "&status=Locked"));
        Assert.Equal([adminId, staffId, customerId], await GetIdsAsync(admin, search + "&status=Active"));
        Assert.Equal([customerId], await GetIdsAsync(admin, search + "&role=Customer&status=Active"));
        Assert.Empty(await GetIdsAsync(admin, search + "&role=Staff&status=Locked"));
    }

    [Fact]
    public async Task List_IsSplitIntoPages()
    {
        var admin = await CreateAdminAsync();
        var name = $"Trang {Guid.NewGuid():N}";
        var (firstId, _) = await AddUserAsync(name, Password, AppRoles.Customer);
        var (secondId, _) = await AddUserAsync(name, Password, AppRoles.Customer);
        var (thirdId, _) = await AddUserAsync(name, Password, AppRoles.Customer);
        var url = $"search={Uri.EscapeDataString(name)}&pageSize=2";

        Assert.Equal([thirdId, secondId], await GetIdsAsync(admin, url + "&page=1"));
        Assert.Equal([firstId], await GetIdsAsync(admin, url + "&page=2"));
        Assert.Equal(3, (await GetListAsync(admin, url)).TotalItems);
    }

    [Theory]
    [InlineData("role=Boss")]
    [InlineData("status=abc")]
    [InlineData("page=0")]
    [InlineData("pageSize=51")]
    public async Task List_WhenQueryIsInvalid_Returns400(string query)
    {
        var admin = await CreateAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/admin/accounts?" + query)).StatusCode);
    }

    [Fact]
    public async Task Lock_StopsOldTokenAndNewLoginUntilUnlocked()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        var client = await LoginAsync(staff.Email);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/admin/orders")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "lock"));

        Assert.Equal(AccountStatus.Locked, (await GetAccountAsync(admin, staff.Email)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(staff.Email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "unlock"));

        Assert.Equal(AccountStatus.Active, (await GetAccountAsync(admin, staff.Email)).Status);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(staff.Email, Password)).StatusCode);
    }

    [Fact]
    public async Task Lock_AlsoWorksForCustomers()
    {
        var admin = await CreateAdminAsync();
        var (id, email) = await AddCustomerAsync(Password);
        var customer = await LoginAsync(email);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, id, "lock"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await customer.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(email, Password)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, id, "unlock"));
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(email, Password)).StatusCode);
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
        Assert.Equal(AccountStatus.Active, (await GetAccountAsync(admin, staff.Email)).Status);
    }

    [Fact]
    public async Task LockAndDemote_WhenTargetIsAnAdmin_Return409()
    {
        var admin = await CreateAdminAsync();
        // Mới nhất ở trên, nên có cả chính quản trị viên đang đăng nhập.
        var adminIds = await GetIdsAsync(admin, "role=Admin");
        Assert.NotEmpty(adminIds);

        foreach (var id in adminIds)
        {
            Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(admin, id, "lock"));
            Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(admin, id, "demote"));
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/accounts")).StatusCode);
    }

    [Fact]
    public async Task Change_WhenTargetDoesNotFit_Returns404()
    {
        var admin = await CreateAdminAsync();
        var (customerId, _) = await AddCustomerAsync(Password);

        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(admin, int.MaxValue, "lock"));
        // Khách thì không có quyền nhân viên để gỡ.
        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(admin, customerId, "demote"));
    }

    [Fact]
    public async Task Promote_ChangesRoleAndRequiresNewLogin()
    {
        var admin = await CreateAdminAsync();
        var (id, email) = await AddCustomerAsync(Password);
        var customer = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await customer.GetAsync("/api/orders")).StatusCode);

        Assert.True((await GetAccountAsync(admin, email)).HasPassword);
        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, id)).StatusCode);

        // Vé cũ còn ghi vai trò khách nên bị từ chối, vé mới thì vào được trang quản trị.
        Assert.Equal(HttpStatusCode.Unauthorized, (await customer.GetAsync("/api/orders")).StatusCode);
        var staff = await LoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/orders")).StatusCode);

        Assert.Equal(AccountRole.Staff, (await GetAccountAsync(admin, email)).Role);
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
        Assert.False((await GetAccountAsync(admin, email)).HasPassword);

        Assert.Equal(HttpStatusCode.Conflict, (await PromoteAsync(admin, id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PromoteAsync(admin, id, "ngan")).StatusCode);
        // Hai lần trên không được đổi vai trò.
        Assert.Equal(AccountRole.Customer, (await GetAccountAsync(admin, email)).Role);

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

        Assert.Equal(AccountRole.Customer, (await GetAccountAsync(admin, staff.Email)).Role);
        Assert.False(await IsInAnnouncementChannelAsync(staff.Id));

        // Gỡ nhầm thì đưa lên lại được.
        Assert.Equal(HttpStatusCode.NoContent, (await PromoteAsync(admin, staff.Id)).StatusCode);
        Assert.True(await IsInAnnouncementChannelAsync(staff.Id));
    }

    // Gỡ quyền không được vô tình mở khóa cho người đang bị khóa.
    [Fact]
    public async Task Demote_WhenLocked_KeepsLock()
    {
        var admin = await CreateAdminAsync();
        var staff = await CreateStaffAsync(admin);
        await ChangeAsync(admin, staff.Id, "lock");

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(admin, staff.Id, "demote"));

        var account = await GetAccountAsync(admin, staff.Email);
        Assert.Equal(AccountRole.Customer, account.Role);
        Assert.Equal(AccountStatus.Locked, account.Status);
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private Task<HttpClient> CreateAdminAsync()
    {
        return _factory.CreateClientWithRolesAsync(AppRoles.Staff, AppRoles.Admin);
    }

    private static Task<HttpResponseMessage> SendCreateAsync(HttpClient admin, string email, string password = Password)
    {
        return admin.PostAsJsonAsync("/api/admin/accounts",
            new CreateStaffAccountRequest { FullName = "Nhân viên test", Email = email, Password = password });
    }

    private static async Task<AccountDto> CreateStaffAsync(HttpClient admin)
    {
        var response = await SendCreateAsync(admin, NewEmail());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AccountDto>(JsonOptions))!;
    }

    private static async Task<PagedResult<AccountDto>> GetListAsync(HttpClient admin, string query)
    {
        return (await admin.GetFromJsonAsync<PagedResult<AccountDto>>("/api/admin/accounts?" + query, JsonOptions))!;
    }

    private static async Task<List<int>> GetIdsAsync(HttpClient admin, string query)
    {
        return (await GetListAsync(admin, query)).Items.Select(a => a.Id).ToList();
    }

    private static async Task<AccountDto> GetAccountAsync(HttpClient admin, string email)
    {
        return Assert.Single((await GetListAsync(admin, "search=" + Uri.EscapeDataString(email))).Items);
    }

    private Task<(int Id, string Email)> AddCustomerAsync(string? password)
    {
        return AddUserAsync("Khách test", password, AppRoles.Customer);
    }

    // password là null thì giống tài khoản tạo bằng Google: không có mật khẩu.
    private async Task<(int Id, string Email)> AddUserAsync(string fullName, string? password, params string[] roles)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = NewEmail();
        var user = new AppUser { FullName = fullName, Email = email, UserName = email };
        var created = password == null
            ? await userManager.CreateAsync(user)
            : await userManager.CreateAsync(user, password);
        Assert.True(created.Succeeded);
        Assert.True((await userManager.AddToRolesAsync(user, roles)).Succeeded);
        return (user.Id, email);
    }

    private static Task<HttpResponseMessage> PromoteAsync(HttpClient admin, int id, string? password = null)
    {
        return admin.PostAsJsonAsync(
            $"/api/admin/accounts/{id}/promote", new PromoteAccountRequest { Password = password });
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
        return (await admin.PostAsync($"/api/admin/accounts/{id}/{action}", null)).StatusCode;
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
