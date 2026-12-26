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
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test lịch sử hoạt động qua API thật: hành động nào được ghi, ghi gì, lọc và chia trang có đúng không.
// Mỗi người dùng trong test có tên riêng, nên tìm theo tên là chỉ thấy hoạt động của test đó.
[Collection(nameof(DatabaseCollection))]
public class ActivityTests : IClassFixture<ApiFactory>
{
    private const string Password = "mat-khau-test";

    // Rộng hơn một ngày ở mỗi đầu, để test không sai khi chạy đúng lúc nửa đêm.
    private static readonly string Recent =
        $"from={DateTime.UtcNow.AddDays(-1):yyyy-MM-dd}&to={DateTime.UtcNow.AddDays(2):yyyy-MM-dd}";

    // API trả vai trò và hành động bằng chữ, nên test cũng phải đọc bằng chữ.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public ActivityTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    [Fact]
    public async Task RegisterAndLogin_AreLoggedButWrongPasswordIsNot()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var name = NewName();
        var email = $"{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateClient();

        (await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest { FullName = name, Email = email, Password = Password })).EnsureSuccessStatusCode();
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "sai-mat-khau" });
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });

        var items = (await GetListAsync(admin.Client, name)).Items;
        Assert.Equal([ActivityAction.LoggedIn, ActivityAction.Registered], items.Select(i => i.Action));
        Assert.All(items, i => Assert.Equal(AccountRole.Customer, i.UserRole));
        Assert.Equal(email, items[0].UserEmail);
    }

    [Fact]
    public async Task CategoryChanges_AreLogged()
    {
        var staff = await AddUserAsync(AppRoles.Staff);
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var oldName = NewName();
        var newName = NewName();

        var created = await staff.Client.PostAsJsonAsync("/api/categories", new SaveCategoryRequest { Name = oldName });
        var id = (await created.Content.ReadFromJsonAsync<CategoryDto>())!.Id;
        await staff.Client.PutAsJsonAsync($"/api/categories/{id}", new SaveCategoryRequest { Name = newName });
        // Lưu lại mà không đổi tên thì không có gì để ghi.
        await staff.Client.PutAsJsonAsync($"/api/categories/{id}", new SaveCategoryRequest { Name = newName });
        await staff.Client.DeleteAsync($"/api/categories/{id}");

        var items = await GetChangesAsync(admin.Client, staff.Name);
        Assert.Equal(
            [ActivityAction.CategoryDeleted, ActivityAction.CategoryRenamed, ActivityAction.CategoryCreated],
            items.Select(i => i.Action));
        Assert.Equal([newName, $"{oldName} → {newName}", oldName], items.Select(i => i.Detail));
        Assert.All(items, i => Assert.Equal(id, i.TargetId));
        Assert.All(items, i => Assert.Equal(AccountRole.Staff, i.UserRole));
    }

    // Thao tác bị từ chối thì không được để lại nhật ký.
    [Fact]
    public async Task FailedChanges_AreNotLogged()
    {
        var staff = await AddUserAsync(AppRoles.Staff);
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var (product, variant) = await AddProductAsync();
        var category = new SaveCategoryRequest { Name = product.Category.Name };

        // Trùng tên, và danh mục còn sản phẩm.
        Assert.Equal(HttpStatusCode.Conflict, (await staff.Client.PostAsJsonAsync("/api/categories", category)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await staff.Client.DeleteAsync($"/api/categories/{product.CategoryId}")).StatusCode);
        // Phân loại vừa bị người khác đổi.
        var request = ToRequest(variant);
        request.Price = 1_000;
        request.RowVersion = [0, 0, 0, 0, 0, 0, 0, 1];
        Assert.Equal(HttpStatusCode.Conflict, (await PutVariantAsync(staff.Client, variant, request)).StatusCode);

        Assert.Empty(await GetChangesAsync(admin.Client, staff.Name));
    }

    [Fact]
    public async Task ProductChanges_AreLoggedWithOldAndNewValues()
    {
        var staff = await AddUserAsync(AppRoles.Staff);
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var (product, variant) = await AddProductAsync();
        var info = new UpdateProductRequest
        {
            CategoryId = product.CategoryId,
            Name = "Chè mới",
            Description = "Mô tả mới",
            ProducerName = product.ProducerName,
            Unit = product.Unit,
            IsHidden = true
        };

        (await staff.Client.PutAsJsonAsync($"/api/admin/products/{product.Id}", info)).EnsureSuccessStatusCode();
        // Lần thứ hai không đổi gì.
        (await staff.Client.PutAsJsonAsync($"/api/admin/products/{product.Id}", info)).EnsureSuccessStatusCode();

        var request = ToRequest(variant);
        request.Price = 60_000;
        request.StockQuantity = 1_200;
        (await PutVariantAsync(staff.Client, variant, request)).EnsureSuccessStatusCode();
        (await staff.Client.PostAsJsonAsync($"/api/admin/products/{product.Id}/variants",
            new SaveVariantRequest { Name = "500g", Price = 200_000, StockQuantity = 5 })).EnsureSuccessStatusCode();

        var items = await GetChangesAsync(admin.Client, staff.Name);
        Assert.Equal(4, items.Count);
        Assert.All(items, i => Assert.Equal(product.Id, i.TargetId));
        Assert.Equal("Chè mới, 500g: giá 200.000 đ, tồn kho 5",
            items.Single(i => i.Action == ActivityAction.VariantCreated).Detail);
        Assert.Equal("Chè mới, 100g: giá 50.000 → 60.000, tồn kho 10 → 1.200",
            items.Single(i => i.Action == ActivityAction.VariantUpdated).Detail);
        Assert.Equal("Chè mới: tên Chè test → Chè mới, sửa mô tả",
            items.Single(i => i.Action == ActivityAction.ProductUpdated).Detail);
        Assert.Equal("Chè mới", items.Single(i => i.Action == ActivityAction.ProductHidden).Detail);
    }

    [Fact]
    public async Task CreateProduct_IsLoggedWithNewId()
    {
        var staff = await AddUserAsync(AppRoles.Staff);
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var (product, _) = await AddProductAsync();

        var response = await staff.Client.PostAsJsonAsync("/api/admin/products", new CreateProductRequest
        {
            CategoryId = product.CategoryId,
            Name = "Mật ong",
            ProducerName = "Cơ sở test",
            Unit = "chai",
            Variants = [new SaveVariantRequest { Name = "Mặc định", Price = 1_000, StockQuantity = 1 }]
        });
        var id = (await response.Content.ReadFromJsonAsync<ManageProductDetailDto>())!.Id;

        var item = Assert.Single(await GetChangesAsync(admin.Client, staff.Name));
        Assert.Equal(ActivityAction.ProductCreated, item.Action);
        Assert.Equal(id, item.TargetId);
        Assert.Equal("Mật ong", item.Detail);
    }

    [Fact]
    public async Task AccountChanges_AreLoggedWithoutStoringPersonalData()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var target = await AddUserAsync(AppRoles.Customer);
        // Khóa hai lần thì chỉ lần đầu là có thay đổi.
        foreach (var action in new[] { "lock", "lock", "unlock" })
        {
            (await admin.Client.PostAsync($"/api/admin/accounts/{target.Id}/{action}", null)).EnsureSuccessStatusCode();
        }

        (await admin.Client.PostAsJsonAsync($"/api/admin/accounts/{target.Id}/promote", new PromoteAccountRequest()))
            .EnsureSuccessStatusCode();
        (await admin.Client.PostAsync($"/api/admin/accounts/{target.Id}/demote", null)).EnsureSuccessStatusCode();
        (await admin.Client.PostAsJsonAsync("/api/admin/accounts", new CreateStaffAccountRequest
        {
            FullName = "Nhân viên mới", Email = $"{Guid.NewGuid():N}@example.com", Password = Password
        })).EnsureSuccessStatusCode();

        var items = await GetChangesAsync(admin.Client, admin.Name);
        Assert.Equal(
            [
                ActivityAction.StaffCreated, ActivityAction.AccountDemoted, ActivityAction.AccountPromoted,
                ActivityAction.AccountUnlocked, ActivityAction.AccountLocked
            ],
            items.Select(i => i.Action));
        Assert.All(items, i => Assert.Equal(AccountRole.Admin, i.UserRole));
        // Trang vẫn hiện tên, nhưng trong bảng chỉ có mã tài khoản.
        Assert.Equal($"{target.Name} ({target.Email})", items[1].Detail);
        await using var db = _database.CreateContext();
        Assert.True(await db.ActivityLogs.Where(l => l.UserId == admin.Id).AllAsync(l => l.Detail == null));
    }

    // Đơn hàng lấy từ OrderStatusHistories, không ghi thêm vào ActivityLogs.
    [Fact]
    public async Task OrderChanges_ComeFromOrderHistoryWithCorrectRole()
    {
        var customer = await AddUserAsync(AppRoles.Customer);
        var staff = await AddUserAsync(AppRoles.Staff);
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var orderId = await CreateOrderAsync(customer.Id);
        await ChangeOrderAsync(s => s.UpdateStatusAsync(orderId, OrderStatus.Confirmed, staff.Id));
        await ChangeOrderAsync(s => s.CancelAsync(orderId, "Lý do test", admin.Id));

        var placed = Assert.Single(await GetChangesAsync(admin.Client, customer.Name, "&role=Customer"));
        Assert.Equal((ActivityAction.OrderPlaced, orderId, AccountRole.Customer),
            (placed.Action, placed.TargetId, placed.UserRole));
        var confirmed = Assert.Single(await GetChangesAsync(admin.Client, staff.Name, "&role=Staff"));
        Assert.Equal((ActivityAction.OrderConfirmed, AccountRole.Staff), (confirmed.Action, confirmed.UserRole));
        var cancelled = Assert.Single(await GetChangesAsync(admin.Client, admin.Name, "&role=Admin"));
        Assert.Equal((ActivityAction.OrderCancelled, AccountRole.Admin), (cancelled.Action, cancelled.UserRole));

        Assert.Empty(await GetChangesAsync(admin.Client, admin.Name, "&role=Staff"));
        await using var db = _database.CreateContext();
        Assert.False(await db.ActivityLogs.AnyAsync(l => l.Action == ActivityAction.OrderPlaced));
    }

    // Được đưa lên nhân viên thì đơn đã đặt và lần đăng nhập trước đó vẫn là của khách.
    [Fact]
    public async Task Role_IsTheOneAtThatTime()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var customer = await AddUserAsync(AppRoles.Customer);
        await CreateOrderAsync(customer.Id);
        (await admin.Client.PostAsJsonAsync(
            $"/api/admin/accounts/{customer.Id}/promote", new PromoteAccountRequest())).EnsureSuccessStatusCode();
        await LoginAsync(customer.Email);

        Assert.Equal([ActivityAction.OrderPlaced, ActivityAction.LoggedIn],
            (await GetListAsync(admin.Client, customer.Name, "&role=Customer")).Items.Select(i => i.Action));
        Assert.Equal([ActivityAction.LoggedIn],
            (await GetListAsync(admin.Client, customer.Name, "&role=Staff")).Items.Select(i => i.Action));
    }

    [Fact]
    public async Task List_FiltersByActionFromBothTables()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var customer = await AddUserAsync(AppRoles.Customer);
        await CreateOrderAsync(customer.Id);

        Assert.Equal([ActivityAction.OrderPlaced, ActivityAction.LoggedIn],
            (await GetListAsync(admin.Client, customer.Name)).Items.Select(i => i.Action));
        Assert.Equal([ActivityAction.OrderPlaced],
            (await GetListAsync(admin.Client, customer.Name, "&action=OrderPlaced")).Items.Select(i => i.Action));
        Assert.Equal([ActivityAction.LoggedIn],
            (await GetListAsync(admin.Client, customer.Name, "&action=LoggedIn")).Items.Select(i => i.Action));
        Assert.Empty((await GetListAsync(admin.Client, customer.Name, "&action=OrderCancelled")).Items);
    }

    // Trộn hai bảng mà chia trang vẫn phải đúng thứ tự, không lặp và không sót.
    [Fact]
    public async Task List_IsSplitIntoPagesAcrossBothTables()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var customer = await AddUserAsync(AppRoles.Customer);
        await CreateOrderAsync(customer.Id);
        await LoginAsync(customer.Email);
        await CreateOrderAsync(customer.Id);

        var first = await GetListAsync(admin.Client, customer.Name, "&pageSize=2&page=1");
        var second = await GetListAsync(admin.Client, customer.Name, "&pageSize=2&page=2");

        Assert.Equal(4, first.TotalItems);
        var items = first.Items.Concat(second.Items).ToList();
        Assert.Equal(
            [ActivityAction.OrderPlaced, ActivityAction.LoggedIn, ActivityAction.OrderPlaced, ActivityAction.LoggedIn],
            items.Select(i => i.Action));
        Assert.Equal(4, items.Select(i => i.Key).Distinct().Count());
    }

    // 17:00 giờ UTC là 0 giờ ngày hôm sau ở Việt Nam.
    [Fact]
    public async Task List_UsesVietnamDays()
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);
        var user = await AddUserAsync(AppRoles.Customer);
        await using (var db = _database.CreateContext())
        {
            foreach (var minute in new[] { -1, 0 })
            {
                db.ActivityLogs.Add(new ActivityLog
                {
                    CreatedAt = new DateTime(2003, 3, 1, 17, 0, 0, DateTimeKind.Utc).AddMinutes(minute),
                    UserId = user.Id,
                    UserRole = AccountRole.Customer,
                    Action = ActivityAction.LoggedIn
                });
            }

            await db.SaveChangesAsync();
        }

        async Task<int> CountAsync(string day) => (await admin.Client.GetFromJsonAsync<PagedResult<ActivityDto>>(
            $"/api/admin/activities?from={day}&to={day}&search={user.Email}", JsonOptions))!.TotalItems;
        Assert.Equal(1, await CountAsync("2003-03-01"));
        Assert.Equal(1, await CountAsync("2003-03-02"));
        Assert.Equal(0, await CountAsync("2003-03-03"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("from=2026-12-02&to=2026-12-01")]
    [InlineData("from=2026-12-01&to=2026-12-02&role=Boss")]
    [InlineData("from=2026-12-01&to=2026-12-02&action=abc")]
    [InlineData("from=2026-12-01&to=2026-12-02&page=0")]
    [InlineData("from=2026-12-01&to=2026-12-02&pageSize=51")]
    public async Task List_WhenQueryIsInvalid_Returns400(string query)
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.Client.GetAsync("/api/admin/activities?" + query)).StatusCode);
    }

    // Không có cách nào sửa hay xóa nhật ký qua API.
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Log_CannotBeChanged(string method)
    {
        var admin = await AddUserAsync(AppRoles.Staff, AppRoles.Admin);

        using var request = new HttpRequestMessage(new HttpMethod(method), "/api/admin/activities");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.Client.SendAsync(request)).StatusCode);
    }

    private record TestUser(int Id, string Name, string Email, HttpClient Client);

    private static string NewName() => $"Test {Guid.NewGuid():N}";

    // Tạo tài khoản có tên riêng rồi đăng nhập thật, nên luôn có sẵn một dòng LoggedIn.
    private async Task<TestUser> AddUserAsync(params string[] roles)
    {
        var name = NewName();
        var email = $"{Guid.NewGuid():N}@example.com";
        int id;
        using (var scope = _factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser { FullName = name, Email = email, UserName = email };
            Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
            Assert.True((await userManager.AddToRolesAsync(user, roles)).Succeeded);
            id = user.Id;
        }

        return new TestUser(id, name, email, await LoginAsync(email));
    }

    private async Task<HttpClient> LoginAsync(string email)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest { Email = email, Password = Password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    private static async Task<PagedResult<ActivityDto>> GetListAsync(HttpClient admin, string search, string more = "")
    {
        return (await admin.GetFromJsonAsync<PagedResult<ActivityDto>>(
            $"/api/admin/activities?{Recent}&search={Uri.EscapeDataString(search)}{more}", JsonOptions))!;
    }

    // Mọi hoạt động của một người, bỏ các lần đăng nhập.
    private static async Task<List<ActivityDto>> GetChangesAsync(HttpClient admin, string search, string more = "")
    {
        return (await GetListAsync(admin, search, more)).Items.Where(i => i.Action != ActivityAction.LoggedIn).ToList();
    }

    private async Task<(Product Product, ProductVariant Variant)> AddProductAsync()
    {
        var variantId = await _database.AddVariantAsync();
        await using var db = _database.CreateContext();
        var variant = await db.ProductVariants
            .Include(v => v.Product.Category)
            .SingleAsync(v => v.Id == variantId);
        return (variant.Product, variant);
    }

    private static UpdateVariantRequest ToRequest(ProductVariant variant)
    {
        return new UpdateVariantRequest
        {
            Name = variant.Name,
            Price = variant.Price,
            StockQuantity = variant.StockQuantity,
            IsHidden = variant.IsHidden,
            RowVersion = variant.RowVersion
        };
    }

    private static Task<HttpResponseMessage> PutVariantAsync(
        HttpClient client, ProductVariant variant, UpdateVariantRequest request)
    {
        return client.PutAsJsonAsync($"/api/admin/products/{variant.ProductId}/variants/{variant.Id}", request);
    }

    private async Task<int> CreateOrderAsync(int customerId)
    {
        var variantId = await _database.AddVariantAsync();
        await using var db = _database.CreateContext();
        var (orderId, _) = await new OrderService(db).CreateAsync(customerId, new CreateOrderRequest
        {
            ReceiverName = "Người nhận test",
            ReceiverPhone = "0900000000",
            ReceiverAddress = "Địa chỉ test",
            Items = [new CreateOrderItemRequest { ProductVariantId = variantId, Quantity = 1 }]
        });
        return orderId!.Value;
    }

    private async Task ChangeOrderAsync(Func<OrderManagementService, Task<OrderChangeResult>> change)
    {
        await using var db = _database.CreateContext();
        Assert.Equal(OrderChangeResult.Success, await change(new OrderManagementService(db, new OrderService(db))));
    }
}
