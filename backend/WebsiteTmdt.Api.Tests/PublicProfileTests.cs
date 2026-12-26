using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test trang cá nhân cho người khác xem: chỉ thấy những gì chủ trang cho phép, không lộ thông tin riêng.
[Collection(nameof(DatabaseCollection))]
public class PublicProfileTests : IClassFixture<ApiFactory>
{
    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public PublicProfileTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    // Tài khoản mới chưa bật gì thì đơn mua phải được giấu.
    [Fact]
    public async Task Purchases_AreHiddenByDefault()
    {
        var owner = await AddCustomerAsync();
        await AddOrderAsync(owner, await _database.AddVariantAsync(), OrderStatus.Completed);

        Assert.Null((await GetAsync(owner)).Purchases);
    }

    [Fact]
    public async Task Purchases_CanBeTurnedOnAndOffByOwner()
    {
        var viewer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var ownerClient = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var email = (await ownerClient.GetFromJsonAsync<ProfileDto>("/api/profile"))!.Email;
        await using var db = _database.CreateContext();
        var owner = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
        await AddOrderAsync(owner, await _database.AddVariantAsync(), OrderStatus.Completed);

        await SaveShowPurchasesAsync(ownerClient, true);
        Assert.Single((await viewer.GetFromJsonAsync<PublicProfileDto>($"/api/users/{owner}"))!.Purchases!);

        await SaveShowPurchasesAsync(ownerClient, false);
        Assert.Null((await viewer.GetFromJsonAsync<PublicProfileDto>($"/api/users/{owner}"))!.Purchases);
    }

    [Fact]
    public async Task Purchases_OnlyCompletedOrdersAndVisibleProductsOncePerProduct()
    {
        var owner = await AddCustomerAsync(showPurchases: true);
        var bought = await _database.AddVariantAsync();
        await AddOrderAsync(owner, bought, OrderStatus.Completed, new DateTime(2026, 1, 1, 3, 0, 0, DateTimeKind.Utc));
        // 18 giờ UTC ngày 5 là 1 giờ sáng ngày 6 ở Việt Nam.
        await AddOrderAsync(owner, bought, OrderStatus.Completed, new DateTime(2026, 1, 5, 18, 0, 0, DateTimeKind.Utc));
        await AddOrderAsync(owner, await _database.AddVariantAsync(), OrderStatus.Shipping);
        await AddOrderAsync(owner, await _database.AddVariantAsync(), OrderStatus.Cancelled);
        await AddOrderAsync(owner, await _database.AddVariantAsync(productHidden: true), OrderStatus.Completed);
        // Đơn của người khác không được lẫn vào.
        await AddOrderAsync(await AddCustomerAsync(), await _database.AddVariantAsync(), OrderStatus.Completed);

        var product = Assert.Single((await GetAsync(owner)).Purchases!);
        Assert.Equal(new DateOnly(2026, 1, 6), product.PurchasedOn);
    }

    // Kiểm tra đúng tên các ô trong JSON: ai thêm ô mới vào DTO này thì test báo, để cân nhắc có lộ gì không.
    [Fact]
    public async Task Response_ContainsOnlyPublicFields()
    {
        var owner = await AddCustomerAsync(showPurchases: true);
        await AddOrderAsync(owner, await _database.AddVariantAsync(), OrderStatus.Completed);
        var viewer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);

        var json = await viewer.GetFromJsonAsync<JsonElement>($"/api/users/{owner}");

        Assert.Equal(
            ["id", "fullName", "avatarUrl", "bio", "joinedOn", "purchases"],
            json.EnumerateObject().Select(p => p.Name));
        Assert.Equal(
            ["productId", "name", "imageUrl", "purchasedOn"],
            json.GetProperty("purchases")[0].EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task NameThatIsAnEmail_IsNotShown()
    {
        var owner = await AddCustomerAsync(useEmailAsName: true);

        Assert.Equal("Khách hàng", (await GetAsync(owner)).FullName);
    }

    [Fact]
    public async Task LockedStaffOrMissingAccount_Returns404()
    {
        var viewer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        var locked = await AddCustomerAsync(isLocked: true);
        var staff = await AddCustomerAsync(role: AppRoles.Staff);

        foreach (var id in new[] { locked, staff, 999_999 })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync($"/api/users/{id}")).StatusCode);
        }
    }

    private async Task<PublicProfileDto> GetAsync(int userId)
    {
        var viewer = await _factory.CreateClientWithRolesAsync(AppRoles.Customer);
        return (await viewer.GetFromJsonAsync<PublicProfileDto>($"/api/users/{userId}"))!;
    }

    private static async Task SaveShowPurchasesAsync(HttpClient client, bool showPurchases)
    {
        var response = await client.PutAsJsonAsync(
            "/api/profile", new UpdateProfileRequest { FullName = "Người dùng test", ShowPurchases = showPurchases });
        response.EnsureSuccessStatusCode();
    }

    private async Task<int> AddCustomerAsync(
        bool showPurchases = false, bool useEmailAsName = false, bool isLocked = false, string role = AppRoles.Customer)
    {
        // Phải gọi trước: API khởi động ở đây và tạo sẵn 3 vai trò.
        _factory.CreateClient();
        await using var db = _database.CreateContext();
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new AppUser
        {
            FullName = useEmailAsName ? email : "Người dùng test",
            Email = email,
            UserName = email,
            ShowPurchases = showPurchases,
            LockoutEnd = isLocked ? AppUser.LockedForever : null
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.UserRoles.Add(new() { UserId = user.Id, RoleId = await db.Roles.Where(r => r.Name == role).Select(r => r.Id).SingleAsync() });
        await db.SaveChangesAsync();
        return user.Id;
    }

    // Ghi thẳng đơn vào database, vì đặt hàng qua service thì không chọn được ngày và trạng thái.
    private async Task AddOrderAsync(int customerId, int variantId, OrderStatus status, DateTime? createdAt = null)
    {
        await using var db = _database.CreateContext();
        db.Orders.Add(new Order
        {
            CustomerId = customerId,
            ReceiverName = "Người nhận",
            ReceiverPhone = "0900000000",
            ReceiverAddress = "Thái Nguyên",
            Status = status,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            Items = [new OrderItem { ProductVariantId = variantId, UnitPrice = 50_000, Quantity = 1 }]
        });
        await db.SaveChangesAsync();
    }
}
