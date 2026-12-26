using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Báo cáo doanh thu: tiền hàng của các đơn "Hoàn thành", xếp theo ngày hoàn thành.
public class RevenueService
{
    // Việt Nam luôn hơn giờ UTC 7 tiếng, không có giờ mùa hè.
    private const int VietnamHours = 7;

    private readonly AppDbContext _db;

    public RevenueService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<RevenueReportDto> GetReportAsync(DateOnly from, DateOnly to)
    {
        // Database lưu giờ UTC, nên 0 giờ ngày 26 ở Việt Nam là 17 giờ ngày 25 trong database.
        var start = from.ToDateTime(TimeOnly.MinValue).AddHours(-VietnamHours);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-VietnamHours);

        // GroupBy gom các đơn cùng ngày. SQL Server tự cộng, không phải tải từng đơn về.
        var rows = await _db.Orders
            .Where(o => o.Status == OrderStatus.Completed && o.CompletedAt >= start && o.CompletedAt < end)
            .GroupBy(o => o.CompletedAt!.Value.AddHours(VietnamHours).Date)
            .Select(g => new { Date = g.Key, Revenue = g.Sum(o => o.Subtotal), OrderCount = g.Count() })
            .ToListAsync();
        var rowsByDate = rows.ToDictionary(r => DateOnly.FromDateTime(r.Date));

        // Database chỉ trả ngày có đơn. Thêm các ngày còn lại để biểu đồ không bị thiếu cột.
        var days = new List<DailyRevenueDto>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var row = rowsByDate.GetValueOrDefault(date);
            days.Add(new DailyRevenueDto
            {
                Date = date,
                Revenue = row?.Revenue ?? 0,
                OrderCount = row?.OrderCount ?? 0
            });
        }

        return new RevenueReportDto
        {
            TotalRevenue = days.Sum(d => d.Revenue),
            OrderCount = days.Sum(d => d.OrderCount),
            Days = days
        };
    }
}
