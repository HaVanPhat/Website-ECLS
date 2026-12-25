using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test phần của khách: tính tiền, trừ kho, chỉ xem đơn của mình và hủy đơn.
[Collection(nameof(DatabaseCollection))]
public class OrderServiceTests
{
    private readonly TestDatabase _database;

    public OrderServiceTests(TestDatabase database)
    {
        _database = database;
    }

    [Fact]
    public async Task Create_CalculatesTotalFromDatabasePrices()
    {
        var customerId = await _database.AddUserAsync();
        var tea = await _database.AddVariantAsync(price: 50_000);
        var honey = await _database.AddVariantAsync(price: 150_000);

        // Chè nằm ở hai dòng: phải được gộp thành một dòng 3 gói.
        var orderId = await PlaceOrderAsync(customerId, (tea, 2), (honey, 1), (tea, 1));

        var order = await GetOrderAsync(customerId, orderId);
        Assert.Equal(300_000, order.Subtotal);
        Assert.Equal(0, order.ShippingFee);
        Assert.Equal(300_000, order.TotalAmount);
        Assert.Equal(2, order.Items.Count);
        Assert.Equal(3, order.Items.Single(i => i.ProductVariantId == tea).Quantity);
    }

    [Fact]
    public async Task Create_SavesPinnedLocation()
    {
        var customerId = await _database.AddUserAsync();
        var request = CreateRequest((await _database.AddVariantAsync(), 1));
        request.Latitude = 21.594212m;
        request.Longitude = 105.848234m;

        await using var db = _database.CreateContext();
        var (orderId, _) = await new OrderService(db).CreateAsync(customerId, request);

        var order = await GetOrderAsync(customerId, orderId!.Value);
        Assert.Equal(21.594212m, order.Latitude);
        Assert.Equal(105.848234m, order.Longitude);
    }

    [Fact]
    public async Task Create_SavesAddressDetail()
    {
        var customerId = await _database.AddUserAsync();
        var request = CreateRequest((await _database.AddVariantAsync(), 1));
        request.AddressDetail = " Tầng 2, phòng 201 ";

        await using var db = _database.CreateContext();
        var (orderId, _) = await new OrderService(db).CreateAsync(customerId, request);

        Assert.Equal("Tầng 2, phòng 201", (await GetOrderAsync(customerId, orderId!.Value)).AddressDetail);
        // Nhân viên cũng thấy để giao đúng chỗ.
        Assert.Equal("Tầng 2, phòng 201", (await new OrderManagementService(db, new OrderService(db)).GetByIdAsync(orderId.Value))!.AddressDetail);
    }

    [Fact]
    public async Task Create_KeepsPriceAtPurchaseTime()
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(price: 100_000);
        var orderId = await PlaceOrderAsync(customerId, (variantId, 1));

        await using (var db = _database.CreateContext())
        {
            var variant = await db.ProductVariants.SingleAsync(v => v.Id == variantId);
            variant.Price = 120_000;
            await db.SaveChangesAsync();
        }

        var order = await GetOrderAsync(customerId, orderId);
        Assert.Equal(100_000, order.Items.Single().UnitPrice);
        Assert.Equal(100_000, order.TotalAmount);
    }

    [Fact]
    public async Task Create_DeductsStock()
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(stock: 10);

        await PlaceOrderAsync(customerId, (variantId, 3));

        Assert.Equal(7, await _database.GetStockAsync(variantId));
    }

    [Fact]
    public async Task Create_WhenOneItemIsShort_ChangesNothing()
    {
        var customerId = await _database.AddUserAsync();
        var enough = await _database.AddVariantAsync(stock: 10);
        var tooFew = await _database.AddVariantAsync(stock: 1);

        await using var db = _database.CreateContext();
        var (orderId, errors) = await new OrderService(db)
            .CreateAsync(customerId, CreateRequest((enough, 2), (tooFew, 2)));

        Assert.Null(orderId);
        Assert.Single(errors);
        // Món đủ hàng đã bị trừ trước đó phải được hoàn lại.
        Assert.Equal(10, await _database.GetStockAsync(enough));
        Assert.Equal(1, await _database.GetStockAsync(tooFew));
        Assert.False(await db.Orders.AnyAsync(o => o.CustomerId == customerId));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Create_WhenVariantOrProductIsHidden_IsRejected(bool variantHidden, bool productHidden)
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(variantHidden: variantHidden, productHidden: productHidden);

        await using var db = _database.CreateContext();
        var (orderId, _) = await new OrderService(db).CreateAsync(customerId, CreateRequest((variantId, 1)));

        Assert.Null(orderId);
        Assert.Equal(10, await _database.GetStockAsync(variantId));
    }

    [Fact]
    public async Task Create_WhenManyCustomersBuyAtOnce_NeverOversells()
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(stock: 3);

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var db = _database.CreateContext();
            return await new OrderService(db).CreateAsync(customerId, CreateRequest((variantId, 1)));
        }));

        Assert.Equal(3, results.Count(r => r.OrderId != null));
        Assert.Equal(0, await _database.GetStockAsync(variantId));
    }

    [Fact]
    public async Task GetList_ReturnsItemsOfEachOrder()
    {
        var customerId = await _database.AddUserAsync();
        var tea = await _database.AddVariantAsync();
        var honey = await _database.AddVariantAsync();
        await PlaceOrderAsync(customerId, (tea, 2), (honey, 1));
        await PlaceOrderAsync(customerId, (tea, 3));

        await using var db = _database.CreateContext();
        var orders = (await new OrderService(db).GetListAsync(customerId, new OrderQuery())).Items;

        // Đơn mới nhất đứng đầu, món của đơn nào nằm đúng đơn đó.
        Assert.Equal([3], orders[0].Items.Select(i => i.Quantity));
        Assert.Equal([2, 1], orders[1].Items.Select(i => i.Quantity));
        Assert.Equal("Chè test", orders[0].Items[0].ProductName);
        Assert.Equal("100g", orders[0].Items[0].VariantName);
        Assert.Equal("gói", orders[0].Items[0].Unit);
    }

    [Fact]
    public async Task OtherCustomer_CannotSeeOrCancelOrder()
    {
        var ownerId = await _database.AddUserAsync();
        var otherId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync();
        var orderId = await PlaceOrderAsync(ownerId, (variantId, 1));

        await using var db = _database.CreateContext();
        var service = new OrderService(db);

        Assert.Null(await service.GetByIdAsync(otherId, orderId));
        Assert.Empty((await service.GetListAsync(otherId, new OrderQuery())).Items);
        Assert.Equal(OrderChangeResult.OrderNotFound, await service.CancelByCustomerAsync(otherId, orderId, null));
        Assert.Equal(9, await _database.GetStockAsync(variantId));
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderChangeResult.Success, 10)]
    [InlineData(OrderStatus.Confirmed, OrderChangeResult.Success, 10)]
    [InlineData(OrderStatus.Shipping, OrderChangeResult.NotAllowed, 8)]
    [InlineData(OrderStatus.Completed, OrderChangeResult.NotAllowed, 8)]
    [InlineData(OrderStatus.Cancelled, OrderChangeResult.NotAllowed, 8)]
    public async Task CancelByCustomer_OnlyBeforeShipping(
        OrderStatus status, OrderChangeResult expectedResult, int expectedStock)
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(stock: 10);
        var orderId = await PlaceOrderAsync(customerId, (variantId, 2));

        await using var db = _database.CreateContext();
        // Đặt thẳng trạng thái cần thử, không đi qua service.
        await db.Orders.Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status));

        var result = await new OrderService(db).CancelByCustomerAsync(customerId, orderId, null);

        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedStock, await _database.GetStockAsync(variantId));
    }

    [Fact]
    public async Task Cancel_WhenClickedManyTimesAtOnce_RestoresStockOnce()
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(stock: 10);
        var orderId = await PlaceOrderAsync(customerId, (variantId, 2));

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            await using var db = _database.CreateContext();
            return await new OrderService(db).CancelByCustomerAsync(customerId, orderId, null);
        }));

        Assert.Single(results, r => r == OrderChangeResult.Success);
        Assert.Equal(10, await _database.GetStockAsync(variantId));
    }

    private static CreateOrderRequest CreateRequest(params (int VariantId, int Quantity)[] items)
    {
        return new CreateOrderRequest
        {
            ReceiverName = "Người nhận test",
            ReceiverPhone = "0900000000",
            ReceiverAddress = "Địa chỉ test",
            Items = items
                .Select(i => new CreateOrderItemRequest { ProductVariantId = i.VariantId, Quantity = i.Quantity })
                .ToList()
        };
    }

    private async Task<int> PlaceOrderAsync(int customerId, params (int VariantId, int Quantity)[] items)
    {
        await using var db = _database.CreateContext();
        var (orderId, errors) = await new OrderService(db).CreateAsync(customerId, CreateRequest(items));
        Assert.Empty(errors);
        return orderId!.Value;
    }

    private async Task<OrderDetailDto> GetOrderAsync(int customerId, int orderId)
    {
        await using var db = _database.CreateContext();
        var order = await new OrderService(db).GetByIdAsync(customerId, orderId);
        Assert.NotNull(order);
        return order;
    }
}
