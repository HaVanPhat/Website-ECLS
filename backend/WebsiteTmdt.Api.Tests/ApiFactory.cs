using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Chạy cả API ngay trong test, không cần mở cổng mạng. Request đi qua đúng các bước trong Program.cs,
// nên kiểm tra được cả vé đăng nhập và vai trò, điều mà gọi thẳng service không làm được.
public class ApiFactory : WebApplicationFactory<Program>
{
    private const string Password = "mat-khau-test";

    // Thư mục tạm cho ảnh và file tải lên trong test, chạy xong thì xóa.
    public string UploadFolder { get; } = Directory.CreateTempSubdirectory("website-tmdt-test-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Không dùng Development, để không đọc appsettings.Development.json và user-secrets,
        // là nơi trỏ tới database thật.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", TestDatabase.ConnectionString);
        builder.UseSetting("Jwt:Key", "khoa-chi-dung-cho-test-khong-phai-khoa-that");
        builder.UseSetting("Uploads:Folder", UploadFolder);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(UploadFolder))
        {
            Directory.Delete(UploadFolder, recursive: true);
        }
    }

    // Tạo tài khoản mới có các vai trò này rồi đăng nhập thật qua API.
    // Client trả về tự gửi kèm vé trong mọi request.
    public async Task<HttpClient> CreateClientWithRolesAsync(params string[] roles)
    {
        // Phải gọi trước: API khởi động ở đây và tạo sẵn 3 vai trò.
        var client = CreateClient();
        var email = $"{Guid.NewGuid():N}@example.com";

        using (var scope = Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser { FullName = "Người dùng test", Email = email, UserName = email };
            Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
            Assert.True((await userManager.AddToRolesAsync(user, roles)).Succeeded);
        }

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = Password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }
}
