using System.Net;
using System.Net.Http.Headers;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test phân quyền: ai gọi được API nào.
// 401 là chưa đăng nhập, 403 là đã đăng nhập nhưng không đúng vai trò.
[Collection(nameof(DatabaseCollection))]
public class AuthorizationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthorizationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // Thêm API mới cần đăng nhập thì thêm một dòng vào danh sách tương ứng.
    public static TheoryData<string, string> StaffEndpoints => new()
    {
        { "POST", "/api/categories" },
        { "PUT", "/api/categories/1" },
        { "DELETE", "/api/categories/1" },
        { "GET", "/api/admin/products" },
        { "GET", "/api/admin/products/1" },
        { "POST", "/api/admin/products" },
        { "PUT", "/api/admin/products/1" },
        { "POST", "/api/admin/products/1/variants" },
        { "PUT", "/api/admin/products/1/variants/1" },
        { "PUT", "/api/admin/products/1/image" },
        { "GET", "/api/admin/orders" },
        { "GET", "/api/admin/orders/1" },
        { "PUT", "/api/admin/orders/1/status" },
        { "POST", "/api/admin/orders/1/cancel" },
        { "GET", "/api/admin/accounts" },
        { "GET", "/api/admin/accounts/1" },
        { "GET", "/api/admin/activities?from=2026-12-01&to=2026-12-31" },
        { "GET", "/api/admin/tasks" },
        { "GET", "/api/admin/tasks/unseen-count" },
        { "GET", "/api/admin/tasks/1/attachment" },
        { "GET", "/api/admin/tasks/1/report" },
        { "POST", "/api/admin/tasks/1/seen" },
        { "POST", "/api/admin/tasks/1/unseen" },
        { "POST", "/api/admin/tasks/1/submit" }
    };

    // Nhân viên thường cũng không được gọi.
    public static TheoryData<string, string> AdminEndpoints => new()
    {
        { "GET", "/api/admin/revenue?from=2026-12-01&to=2026-12-31" },
        { "POST", "/api/admin/accounts" },
        { "POST", "/api/admin/accounts/1/lock" },
        { "POST", "/api/admin/accounts/1/unlock" },
        { "POST", "/api/admin/accounts/1/promote" },
        { "POST", "/api/admin/accounts/1/demote" },
        { "GET", "/api/admin/tasks/assignees" },
        { "POST", "/api/admin/tasks" },
        { "PUT", "/api/admin/tasks/1" },
        { "POST", "/api/admin/tasks/1/approve" },
        { "POST", "/api/admin/tasks/1/return" }
    };

    public static TheoryData<string, string> CustomerEndpoints => new()
    {
        { "GET", "/api/orders" },
        { "GET", "/api/orders/1" },
        { "POST", "/api/orders" },
        { "POST", "/api/orders/1/cancel" },
        { "GET", "/api/addresses" },
        { "POST", "/api/addresses" },
        { "PUT", "/api/addresses/1" },
        { "DELETE", "/api/addresses/1" },
        { "PUT", "/api/addresses/1/default" },
        { "GET", "/api/geocoding/reverse?latitude=21.5&longitude=105.8" },
        { "GET", "/api/geocoding/search?address=Thai-Nguyen" }
    };

    // Vai trò nào cũng gọi được, miễn là đã đăng nhập.
    public static TheoryData<string, string> SignedInEndpoints => new()
    {
        { "GET", "/api/profile" },
        { "GET", "/api/users/1" },
        { "PUT", "/api/profile" },
        { "PUT", "/api/profile/avatar" },
        { "DELETE", "/api/profile/avatar" },
        { "PUT", "/api/profile/password" }
    };

    [Theory]
    [InlineData("/api/categories")]
    [InlineData("/api/products")]
    public async Task PublicEndpoint_WithoutLogin_IsAllowed(string url)
    {
        Assert.Equal(HttpStatusCode.OK, await SendAsync(_factory.CreateClient(), "GET", url));
    }

    [Theory]
    [MemberData(nameof(StaffEndpoints))]
    [MemberData(nameof(AdminEndpoints))]
    [MemberData(nameof(CustomerEndpoints))]
    [MemberData(nameof(SignedInEndpoints))]
    public async Task ProtectedEndpoint_WithoutLogin_Returns401(string method, string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(_factory.CreateClient(), method, url));
    }

    [Theory]
    [MemberData(nameof(StaffEndpoints))]
    public async Task StaffEndpoint_AsCustomer_Returns403(string method, string url)
    {
        var client = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(client, method, url));
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task AdminEndpoint_AsStaffOrCustomer_Returns403(string method, string url)
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var customer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(staff, method, url));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(customer, method, url));
    }

    [Theory]
    [MemberData(nameof(CustomerEndpoints))]
    public async Task CustomerEndpoint_AsStaff_Returns403(string method, string url)
    {
        var client = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(client, method, url));
    }

    // Phải có phần này: nếu API chặn tất cả mọi người thì các test 401, 403 ở trên vẫn đạt.
    [Fact]
    public async Task CorrectRole_IsAllowed()
    {
        var customer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var admin = await _factory.CreateClientWithRolesAsync(AppRoles.Staff, AppRoles.Admin);

        Assert.Equal(HttpStatusCode.OK, await SendAsync(customer, "GET", "/api/profile"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/profile"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", "/api/profile"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(customer, "GET", "/api/orders"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(customer, "GET", "/api/addresses"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/admin/orders"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/admin/products"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/admin/accounts"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/admin/tasks"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(staff, "GET", "/api/admin/activities?from=2026-12-01&to=2026-12-31"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", "/api/admin/orders"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", "/api/admin/accounts"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", "/api/admin/revenue?from=2026-12-01&to=2026-12-31"));
        Assert.Equal(HttpStatusCode.OK, await SendAsync(admin, "GET", "/api/admin/activities?from=2026-12-01&to=2026-12-31"));
    }

    // Vé có ba phần cách nhau bằng dấu chấm, phần cuối là chữ ký.
    // Ở đây ghép nội dung vé của nhân viên với chữ ký của khách, giống một vé bị sửa.
    [Fact]
    public async Task TokenWithWrongSignature_Returns401()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var customer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var staffToken = staff.DefaultRequestHeaders.Authorization!.Parameter!.Split('.');
        var customerToken = customer.DefaultRequestHeaders.Authorization!.Parameter!.Split('.');

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", $"{staffToken[0]}.{staffToken[1]}.{customerToken[2]}");

        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, "GET", "/api/admin/orders"));
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }
}
