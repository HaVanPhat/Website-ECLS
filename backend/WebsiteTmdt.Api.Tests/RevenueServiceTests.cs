using System.Net;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Test báo cáo doanh thu: đơn nào được tính, tính vào ngày nào.
// Mỗi test dùng một năm riêng trong quá khứ, để không cộng nhầm đơn của test khác.
[Collection(nameof(DatabaseCollection))]
public class RevenueServiceTests : IClassFixture<ApiFactory>
{
    private readonly TestDatabase _database;
    private readonly ApiFactory _factory;

    public RevenueServiceTests(TestDatabase database, ApiFactory factory)
    {
        _database = database;
        _factory = factory;
    }

    [Fact]
    public async Task Report_SumsOrdersOfEachDayAndFillsEmptyDays()
    {
        await AddOrderAsync(100_000, OrderStatus.Completed, Utc(2001, 3, 1, 3, 0));
        await AddOrderAsync(50_000, OrderStatus.Completed, Utc(2001, 3, 1, 5, 0));
        await AddOrderAsync(30_000, OrderStatus.Completed, Utc(2001, 3, 3, 3, 0));

        var report = await GetReportAsync(new DateOnly(2001, 3, 1), new DateOnly(2001, 3, 3));

        Assert.Equal(180_000, report.TotalRevenue);
        Assert.Equal(3, report.OrderCount);
        Assert.Equal([150_000m, 0m, 30_000m], report.Days.Select(d => d.Revenue));
        Assert.Equal([2, 0, 1], report.Days.Select(d => d.OrderCount));
        Assert.Equal(new DateOnly(2001, 3, 2), report.Days[1].Date);
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Shipping)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task Report_IgnoresOrdersThatAreNotCompleted(OrderStatus status)
    {
        // Vẫn điền CompletedAt để chắc rằng báo cáo có xét trạng thái.
        await AddOrderAsync(100_000, status, Utc(2002, 3, 1, 3, 0));

        var report = await GetReportAsync(new DateOnly(2002, 3, 1), new DateOnly(2002, 3, 1));

        Assert.Equal(0, report.TotalRevenue);
        Assert.Equal(0, report.OrderCount);
    }

    // 17:00 giờ UTC là 0 giờ ngày hôm sau ở Việt Nam.
    [Fact]
    public async Task Report_UsesVietnamDays()
    {
        await AddOrderAsync(1_000, OrderStatus.Completed, Utc(2003, 3, 1, 16, 59));
        await AddOrderAsync(2_000, OrderStatus.Completed, Utc(2003, 3, 1, 17, 0));
        await AddOrderAsync(4_000, OrderStatus.Completed, Utc(2003, 3, 2, 16, 59));
        await AddOrderAsync(8_000, OrderStatus.Completed, Utc(2003, 3, 2, 17, 0));

        var report = await GetReportAsync(new DateOnly(2003, 3, 2), new DateOnly(2003, 3, 2));

        Assert.Equal(6_000, report.TotalRevenue);
        Assert.Equal(2, Assert.Single(report.Days).OrderCount);
    }

    // Đơn đặt cuối năm, giao xong đầu năm sau thì tính vào năm sau.
    [Fact]
    public async Task Report_UsesCompletedDateInsteadOfOrderDate()
    {
        await AddOrderAsync(100_000, OrderStatus.Completed, Utc(2005, 1, 2, 3, 0), createdAt: Utc(2004, 12, 31, 3, 0));

        Assert.Equal(0, (await GetReportAsync(new DateOnly(2004, 12, 1), new DateOnly(2004, 12, 31))).TotalRevenue);
        Assert.Equal(100_000, (await GetReportAsync(new DateOnly(2005, 1, 1), new DateOnly(2005, 1, 31))).TotalRevenue);
    }

    [Fact]
    public async Task Report_DoesNotIncludeShippingFee()
    {
        await AddOrderAsync(100_000, OrderStatus.Completed, Utc(2006, 3, 1, 3, 0), shippingFee: 20_000);

        Assert.Equal(100_000, (await GetReportAsync(new DateOnly(2006, 3, 1), new DateOnly(2006, 3, 1))).TotalRevenue);
    }

    [Theory]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData("?from=2026-12-02&to=2026-12-01", HttpStatusCode.BadRequest)]
    [InlineData("?from=abc&to=2026-12-01", HttpStatusCode.BadRequest)]
    [InlineData("?from=0001-01-01&to=0001-01-02", HttpStatusCode.BadRequest)]
    [InlineData("?from=9999-12-31&to=9999-12-31", HttpStatusCode.BadRequest)]
    [InlineData("?from=2024-01-01&to=2024-12-31", HttpStatusCode.OK)]
    [InlineData("?from=2024-01-01&to=2025-01-01", HttpStatusCode.BadRequest)]
    public async Task Endpoint_ChecksDateRange(string query, HttpStatusCode expected)
    {
        var admin = await _factory.CreateClientWithRolesAsync(AppRoles.Staff, AppRoles.Admin);

        Assert.Equal(expected, (await admin.GetAsync("/api/admin/revenue" + query)).StatusCode);
    }

    private static DateTime Utc(int year, int month, int day, int hour, int minute)
    {
        return new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);
    }

    // Ghi thẳng đơn vào database, vì đặt hàng qua service thì không chọn được ngày trong quá khứ.
    private async Task AddOrderAsync(
        decimal subtotal, OrderStatus status, DateTime completedAt, decimal shippingFee = 0, DateTime? createdAt = null)
    {
        var customerId = await _database.AddUserAsync();
        await using var db = _database.CreateContext();
        db.Orders.Add(new Order
        {
            CustomerId = customerId,
            ReceiverName = "Người nhận test",
            ReceiverPhone = "0900000000",
            ReceiverAddress = "Địa chỉ test",
            Subtotal = subtotal,
            ShippingFee = shippingFee,
            TotalAmount = subtotal + shippingFee,
            Status = status,
            CreatedAt = createdAt ?? completedAt,
            CompletedAt = completedAt
        });
        await db.SaveChangesAsync();
    }

    private async Task<RevenueReportDto> GetReportAsync(DateOnly from, DateOnly to)
    {
        await using var db = _database.CreateContext();
        return await new RevenueService(db).GetReportAsync(from, to);
    }
}
