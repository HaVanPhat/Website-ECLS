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

// Test trang cá nhân: sửa họ tên, giới thiệu, ảnh đại diện, đổi mật khẩu, và vé cũ hết dùng được sau khi đổi mật khẩu.
[Collection(nameof(DatabaseCollection))]
public class ProfileTests : IClassFixture<ApiFactory>
{
    private const string OldPassword = "mat-khau-cu";
    private const string NewPassword = "mat-khau-moi";

    // Chỉ cần đúng phần đầu file, backend không đọc phần còn lại.
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5];
    private static readonly byte[] JpgBytes = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6, 7, 8, 9];

    // API trả vai trò bằng chữ, nên test cũng phải đọc bằng chữ.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public ProfileTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    [Fact]
    public async Task UpdateName_SavesTrimmedNameAndLogsOnce()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);

        var first = await client.PutAsJsonAsync("/api/profile", new UpdateProfileRequest { FullName = "  Tên mới  " });
        // Lưu lại mà không đổi gì thì không ghi thêm nhật ký.
        await client.PutAsJsonAsync("/api/profile", new UpdateProfileRequest { FullName = "Tên mới" });

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        var profile = await client.GetFromJsonAsync<ProfileDto>("/api/profile");
        Assert.Equal("Tên mới", profile!.FullName);
        Assert.Equal(user.Email, profile.Email);
        Assert.True(profile.HasPassword);
        Assert.Equal([ActivityAction.ProfileUpdated], await GetActionsAsync(user));
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task UpdateName_BlankOrTooLong_Returns400(string? name)
    {
        var client = await LoginAsync(await AddUserAsync(), OldPassword);

        var response = await client.PutAsJsonAsync(
            "/api/profile", new UpdateProfileRequest { FullName = name ?? new string('a', 101) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBio_SavesAndBlankClearsIt()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);

        await client.PutAsJsonAsync(
            "/api/profile", new UpdateProfileRequest { FullName = "Tên cũ", Bio = " Dòng một\nDòng hai " });
        Assert.Equal("Dòng một\nDòng hai", (await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.Bio);

        await client.PutAsJsonAsync("/api/profile", new UpdateProfileRequest { FullName = "Tên cũ", Bio = "  " });
        Assert.Null((await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.Bio);

        var tooLong = await client.PutAsJsonAsync(
            "/api/profile", new UpdateProfileRequest { FullName = "Tên cũ", Bio = new string('a', 301) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);

        // Nhật ký chỉ nói mục nào đã đổi, không chép nội dung giới thiệu.
        await using var db = _database.CreateContext();
        var details = await db.ActivityLogs
            .Where(l => l.UserId == user.Id && l.Action == ActivityAction.ProfileUpdated)
            .Select(l => l.Detail)
            .ToListAsync();
        Assert.Equal(["Giới thiệu", "Giới thiệu"], details);
    }

    [Fact]
    public async Task Avatar_CanBeReplacedAndRemoved()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);

        Assert.Equal(HttpStatusCode.NoContent, (await UploadAvatarAsync(client, PngBytes)).StatusCode);
        var firstUrl = (await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.AvatarUrl!;
        Assert.Equal(PngBytes, await client.GetByteArrayAsync(firstUrl));

        await UploadAvatarAsync(client, JpgBytes);
        var secondUrl = (await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.AvatarUrl!;
        Assert.Equal(JpgBytes, await client.GetByteArrayAsync(secondUrl));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(firstUrl)).StatusCode);

        await client.DeleteAsync("/api/profile/avatar");
        // Gỡ lần nữa thì không có gì thay đổi, nên không ghi thêm nhật ký.
        await client.DeleteAsync("/api/profile/avatar");
        Assert.Null((await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.AvatarUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(secondUrl)).StatusCode);
        Assert.Equal(
            [ActivityAction.AvatarChanged, ActivityAction.AvatarChanged, ActivityAction.AvatarChanged],
            await GetActionsAsync(user));
    }

    [Fact]
    public async Task Avatar_NotAnImageOrTooLarge_IsRejected()
    {
        var client = await LoginAsync(await AddUserAsync(), OldPassword);
        var tooLarge = new byte[5 * 1024 * 1024 + 1];
        PngBytes.CopyTo(tooLarge, 0);

        var notImage = await UploadAvatarAsync(client, "<script>alert(1)</script>"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, notImage.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAvatarAsync(client, tooLarge)).StatusCode);
        Assert.Null((await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.AvatarUrl);
    }

    // Nhân viên xem được trang cá nhân của người khác từ trang quản trị.
    [Fact]
    public async Task Staff_CanViewAnotherProfile()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);
        await client.PutAsJsonAsync("/api/profile", new UpdateProfileRequest { FullName = "Tên cũ", Bio = "Xin chào" });
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);

        var account = await staff.GetFromJsonAsync<AccountDetailDto>($"/api/admin/accounts/{user.Id}", JsonOptions);

        Assert.Equal(user.Email, account!.Email);
        Assert.Equal("Xin chào", account.Bio);
        Assert.Equal(AccountRole.Customer, account.Role);
        Assert.Equal(HttpStatusCode.NotFound, (await staff.GetAsync("/api/admin/accounts/999999")).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_EndsOtherSessionsAndKeepsThisOne()
    {
        var user = await AddUserAsync();
        var thisDevice = await LoginAsync(user, OldPassword);
        var otherDevice = await LoginAsync(user, OldPassword);

        var response = await ChangePasswordAsync(thisDevice, OldPassword, NewPassword);

        response.EnsureSuccessStatusCode();
        var newLogin = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherDevice.GetAsync("/api/profile")).StatusCode);
        // Vé cũ của chính máy này cũng hết dùng được, phải dùng vé mới vừa nhận.
        Assert.Equal(HttpStatusCode.Unauthorized, (await thisDevice.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateClient(newLogin!.Token).GetAsync("/api/profile")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendLoginAsync(user, OldPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(user, NewPassword)).StatusCode);
        Assert.Equal([ActivityAction.PasswordChanged], await GetActionsAsync(user));
    }

    // Đổi mật khẩu của người này không được làm người khác bị thoát.
    [Fact]
    public async Task ChangePassword_DoesNotAffectOtherAccounts()
    {
        var other = await LoginAsync(await AddUserAsync(), OldPassword);

        await ChangePasswordAsync(await LoginAsync(await AddUserAsync(), OldPassword), OldPassword, NewPassword);

        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/profile")).StatusCode);
    }

    [Theory]
    [InlineData("sai-mat-khau", NewPassword)]
    [InlineData(null, NewPassword)]
    [InlineData(OldPassword, "ngan")]
    public async Task ChangePassword_InvalidRequest_Returns400AndChangesNothing(string? current, string newPassword)
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);

        var response = await ChangePasswordAsync(client, current, newPassword);

        // 400 chứ không phải 401, để frontend không tưởng là vé hết hạn.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(user, OldPassword)).StatusCode);
        Assert.Empty(await GetActionsAsync(user));
    }

    [Fact]
    public async Task ChangePassword_WrongFiveTimes_IsLockedEvenWithCorrectPassword()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);
        for (var i = 0; i < 5; i++)
        {
            await ChangePasswordAsync(client, "sai-mat-khau", NewPassword);
        }

        var response = await ChangePasswordAsync(client, OldPassword, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("5 phút", await response.Content.ReadAsStringAsync());
        // Khóa tạm không làm người đang đăng nhập bị thoát.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/profile")).StatusCode);
    }

    // Tài khoản tạo bằng Google: lần đầu đặt mật khẩu thì không hỏi mật khẩu hiện tại, từ lần sau thì có.
    [Fact]
    public async Task AccountWithoutPassword_CanSetOneThenMustEnterIt()
    {
        var user = await AddUserAsync();
        var client = await LoginAsync(user, OldPassword);
        await RemovePasswordHashAsync(user);
        Assert.False((await client.GetFromJsonAsync<ProfileDto>("/api/profile"))!.HasPassword);

        var response = await ChangePasswordAsync(client, null, NewPassword);

        response.EnsureSuccessStatusCode();
        var newClient = CreateClient((await response.Content.ReadFromJsonAsync<LoginResponse>())!.Token);
        Assert.True((await newClient.GetFromJsonAsync<ProfileDto>("/api/profile"))!.HasPassword);
        Assert.Equal(HttpStatusCode.OK, (await SendLoginAsync(user, NewPassword)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest, (await ChangePasswordAsync(newClient, null, "mat-khau-khac")).StatusCode);
        Assert.Equal([ActivityAction.PasswordSet], await GetActionsAsync(user));
    }

    private static async Task<HttpResponseMessage> UploadAvatarAsync(HttpClient client, byte[] bytes)
    {
        // "file" phải trùng tên tham số của controller.
        using var form = new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", "anh.png" } };
        return await client.PutAsync("/api/profile/avatar", form);
    }

    private static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string? current, string newPassword)
    {
        return client.PutAsJsonAsync("/api/profile/password",
            new ChangePasswordRequest { CurrentPassword = current, NewPassword = newPassword });
    }

    private async Task<AppUser> AddUserAsync()
    {
        // Phải gọi trước: API khởi động ở đây và tạo sẵn 3 vai trò.
        _factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new AppUser { FullName = "Tên cũ", Email = email, UserName = email };
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.True((await userManager.CreateAsync(user, OldPassword)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, AppRoles.Customer)).Succeeded);
        return user;
    }

    private Task<HttpResponseMessage> SendLoginAsync(AppUser user, string password)
    {
        return _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = user.Email!, Password = password });
    }

    private async Task<HttpClient> LoginAsync(AppUser user, string password)
    {
        var response = await SendLoginAsync(user, password);
        response.EnsureSuccessStatusCode();
        return CreateClient((await response.Content.ReadFromJsonAsync<LoginResponse>())!.Token);
    }

    private HttpClient CreateClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // Xóa thẳng trong database để giả lập tài khoản Google mà vé đang dùng vẫn còn hiệu lực.
    private async Task RemovePasswordHashAsync(AppUser user)
    {
        await using var db = _database.CreateContext();
        await db.Users.Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordHash, (string?)null));
    }

    // Bỏ qua các dòng đăng nhập, vì test nào cũng đăng nhập.
    private async Task<List<ActivityAction>> GetActionsAsync(AppUser user)
    {
        await using var db = _database.CreateContext();
        return await db.ActivityLogs
            .Where(l => l.UserId == user.Id && l.Action != ActivityAction.LoggedIn)
            .OrderBy(l => l.Id)
            .Select(l => l.Action)
            .ToListAsync();
    }
}
