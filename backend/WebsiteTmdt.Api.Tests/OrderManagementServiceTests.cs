using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test phần của nhân viên: chuyển trạng thái đúng thứ tự, lịch sử và hủy đơn.
[Collection(nameof(DatabaseCollection))]
public class OrderManagementServiceTests
{
    private readonly TestDatabase _database;

    public OrderManagementServiceTests(TestDatabase database)
    {
        _database = database;
    }

    [Fact]
    public async Task UpdateStatus_GoesThroughEveryStepAndKeepsHistory()
    {
        var staffId = await _database.AddUserAsync();
        var (orderId, _) = await PlaceOrderAsync();

        Assert.Equal(OrderChangeResult.Success, await UpdateStatusAsync(orderId, OrderStatus.Confirmed, staffId));
        Assert.Equal(OrderChangeResult.Success, await UpdateStatusAsync(orderId, OrderStatus.Shipping, staffId));
        Assert.Equal(OrderChangeResult.Success, await UpdateStatusAsync(orderId, OrderStatus.Completed, staffId));

        var order = await GetOrderAsync(orderId);
        Assert.NotNull(order.CompletedAt);
        Assert.Null(order.NextStatus);
        Assert.False(order.CanCancel);
        Assert.Equal(
            [OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Shipping, OrderStatus.Completed],
            order.StatusHistories.Select(h => h.ToStatus));
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Shipping)]
    [InlineData(OrderStatus.Completed)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task UpdateStatus_WhenNotTheNextStep_IsRejected(OrderStatus newStatus)
    {
        var staffId = await _database.AddUserAsync();
        var (orderId, _) = await PlaceOrderAsync();

        Assert.Equal(OrderChangeResult.NotAllowed, await UpdateStatusAsync(orderId, newStatus, staffId));

        var order = await GetOrderAsync(orderId);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Single(order.StatusHistories);
    }

    [Fact]
    public async Task Cancel_WhileShipping_RestoresStockAndKeepsReason()
    {
        var staffId = await _database.AddUserAsync();
        var (orderId, variantId) = await PlaceOrderAsync();
        await UpdateStatusAsync(orderId, OrderStatus.Confirmed, staffId);
        await UpdateStatusAsync(orderId, OrderStatus.Shipping, staffId);

        Assert.Equal(OrderChangeResult.Success, await CancelAsync(orderId, staffId));

        var order = await GetOrderAsync(orderId);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Khách không nhận hàng", order.CancelReason);
        Assert.Equal(10, await _database.GetStockAsync(variantId));
    }

    [Fact]
    public async Task Cancel_WhenCompleted_IsRejected()
    {
        var staffId = await _database.AddUserAsync();
        var (orderId, variantId) = await PlaceOrderAsync();
        await UpdateStatusAsync(orderId, OrderStatus.Confirmed, staffId);
        await UpdateStatusAsync(orderId, OrderStatus.Shipping, staffId);
        await UpdateStatusAsync(orderId, OrderStatus.Completed, staffId);

        Assert.Equal(OrderChangeResult.NotAllowed, await CancelAsync(orderId, staffId));
        Assert.Equal(8, await _database.GetStockAsync(variantId));
    }

    // Thiếu nhãn UTC thì giao diện hiện lệch 7 tiếng so với giờ Việt Nam.
    [Fact]
    public async Task Times_AreReadBackAsUtc()
    {
        var staffId = await _database.AddUserAsync();
        var (orderId, _) = await PlaceOrderAsync();
        await UpdateStatusAsync(orderId, OrderStatus.Confirmed, staffId);
        await UpdateStatusAsync(orderId, OrderStatus.Shipping, staffId);
        await UpdateStatusAsync(orderId, OrderStatus.Completed, staffId);

        var order = await GetOrderAsync(orderId);

        Assert.Equal(DateTimeKind.Utc, order.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, order.CompletedAt!.Value.Kind);
        Assert.All(order.StatusHistories, h => Assert.Equal(DateTimeKind.Utc, h.ChangedAt.Kind));
    }

    // Tạo sẵn một đơn 2 gói từ kho 10 gói, nên sau khi đặt kho còn 8.
    private async Task<(int OrderId, int VariantId)> PlaceOrderAsync()
    {
        var customerId = await _database.AddUserAsync();
        var variantId = await _database.AddVariantAsync(stock: 10);

        await using var db = _database.CreateContext();
        var (orderId, _) = await new OrderService(db).CreateAsync(customerId, new CreateOrderRequest
        {
            ReceiverName = "Người nhận test",
            ReceiverPhone = "0900000000",
            ReceiverAddress = "Địa chỉ test",
            Items = [new CreateOrderItemRequest { ProductVariantId = variantId, Quantity = 2 }]
        });
        return (orderId!.Value, variantId);
    }

    // Mỗi thao tác dùng một DbContext mới, giống mỗi request trong thực tế.
    private async Task<OrderChangeResult> UpdateStatusAsync(int orderId, OrderStatus newStatus, int staffId)
    {
        await using var db = _database.CreateContext();
        return await CreateService(db).UpdateStatusAsync(orderId, newStatus, staffId);
    }

    private async Task<OrderChangeResult> CancelAsync(int orderId, int staffId)
    {
        await using var db = _database.CreateContext();
        return await CreateService(db).CancelAsync(orderId, "Khách không nhận hàng", staffId);
    }

    private async Task<ManageOrderDetailDto> GetOrderAsync(int orderId)
    {
        await using var db = _database.CreateContext();
        var order = await CreateService(db).GetByIdAsync(orderId);
        Assert.NotNull(order);
        return order;
    }

    private static OrderManagementService CreateService(AppDbContext db)
    {
        return new OrderManagementService(db, new OrderService(db));
    }
}
