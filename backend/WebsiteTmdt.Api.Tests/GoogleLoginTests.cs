using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test đăng nhập bằng Google: ai vào được, và người lạ không chiếm được tài khoản trùng email.
[Collection(nameof(DatabaseCollection))]
public class GoogleLoginTests : IClassFixture<ApiFactory>
{
    private const string Password = "mat-khau-test";

    private readonly TestDatabase _database;
    private readonly ApiFactory _realFactory;
    private readonly WebApplicationFactory<Program> _factory;

    public GoogleLoginTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _realFactory = factory;
        // Thay phần hỏi Google bằng bản giả, mọi thứ còn lại chạy như thật.
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<IGoogleTokenVerifier, FakeGoogleTokenVerifier>()));
    }

    [Fact]
    public async Task NewEmail_CreatesCustomerOnlyOnce()
    {
        var email = NewEmail();

        var first = await LoginAsync("ma-1-" + email, email);
        var second = await LoginAsync("ma-1-" + email, email);

        Assert.Equal([AppRoles.Customer], first.User.Roles);
        Assert.Equal("Khách Google", first.User.FullName);
        Assert.Equal(first.User.Id, second.User.Id);

        // Vé nhận được phải dùng được như vé đăng nhập thường.
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/orders")).StatusCode);
    }

    [Fact]
    public async Task LinkedAccount_StillWorksAfterGoogleEmailChanges()
    {
        var email = NewEmail();
        var first = await LoginAsync("ma-2-" + email, email);

        var second = await LoginAsync("ma-2-" + email, NewEmail());

        Assert.Equal(first.User.Id, second.User.Id);
    }

    [Fact]
    public async Task ExistingEmail_RequiresPasswordOnce()
    {
        var email = NewEmail();
        var userId = await AddUserAsync(email, AppRoles.Customer);
        var subject = "ma-3-" + email;

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(subject, email)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(subject, email, "sai-mat-khau")).StatusCode);
        // Hai lần trên không được để lại liên kết nào.
        Assert.False(await HasGoogleLoginAsync(userId));

        var linked = await SendAsync(subject, email, Password);
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        Assert.Equal(userId, (await linked.Content.ReadFromJsonAsync<LoginResponse>())!.User.Id);

        // Đã liên kết thì lần sau không hỏi mật khẩu nữa.
        Assert.Equal(userId, (await LoginAsync(subject, email)).User.Id);
    }

    [Fact]
    public async Task WrongPasswordFiveTimes_LocksAccount()
    {
        var email = NewEmail();
        await AddUserAsync(email, AppRoles.Customer);

        for (var i = 0; i < 5; i++)
        {
            await SendAsync("ma-4-" + email, email, "sai-mat-khau");
        }

        var response = await SendAsync("ma-4-" + email, email, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LockedLinkedAccount_IsRejected()
    {
        var email = NewEmail();
        var login = await LoginAsync("ma-5-" + email, email);

        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await userManager.FindByIdAsync(login.User.Id.ToString());
            await userManager.SetLockoutEndDateAsync(user!, DateTimeOffset.UtcNow.AddDays(1));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync("ma-5-" + email, email)).StatusCode);
    }

    // Đúng cả mật khẩu cũng không được, vì tài khoản nhân viên chỉ dùng trang đăng nhập thường.
    [Fact]
    public async Task StaffAccount_IsRejected()
    {
        var email = NewEmail();
        var userId = await AddUserAsync(email, AppRoles.Staff);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync("ma-6-" + email, email, Password)).StatusCode);
        Assert.False(await HasGoogleLoginAsync(userId));
    }

    // Hai test này dùng phần kiểm tra thật, không dùng bản giả.
    [Theory]
    [InlineData("")]
    [InlineData("client-id-cho-test")]
    public async Task ForgedToken_IsRejected(string clientId)
    {
        var client = _realFactory
            .WithWebHostBuilder(builder => builder.UseSetting("Google:ClientId", clientId))
            .CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/google", new GoogleLoginRequest { IdToken = "khong-phai-token-that" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    // Bản giả đọc mã và email ngay trong token, cách nhau bằng dấu |.
    private Task<HttpResponseMessage> SendAsync(string subject, string email, string? password = null)
    {
        return _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/google", new GoogleLoginRequest { IdToken = $"{subject}|{email}", Password = password });
    }

    private async Task<LoginResponse> LoginAsync(string subject, string email)
    {
        var response = await SendAsync(subject, email);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    private async Task<int> AddUserAsync(string email, string role)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { FullName = "Người dùng test", Email = email, UserName = email };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        return user.Id;
    }

    private async Task<bool> HasGoogleLoginAsync(int userId)
    {
        await using var db = _database.CreateContext();
        return await db.UserLogins.AnyAsync(l => l.UserId == userId);
    }

    private class FakeGoogleTokenVerifier : IGoogleTokenVerifier
    {
        public Task<GoogleAccount?> VerifyAsync(string idToken)
        {
            var parts = idToken.Split('|');
            return Task.FromResult<GoogleAccount?>(new GoogleAccount(parts[0], parts[1], "Khách Google"));
        }
    }
}
