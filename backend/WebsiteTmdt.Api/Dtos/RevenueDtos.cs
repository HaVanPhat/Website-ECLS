namespace WebsiteTmdt.Api.Dtos;

// Báo cáo doanh thu chỉ lọc theo khoảng ngày.
public class RevenueQuery : DateRangeQuery;

public class RevenueReportDto
{
    public required decimal TotalRevenue { get; set; }
    public required int OrderCount { get; set; }

    // Đủ mọi ngày trong khoảng, ngày không có đơn thì bằng 0.
    public required List<DailyRevenueDto> Days { get; set; }
}

public class DailyRevenueDto
{
    public required DateOnly Date { get; set; }
    public required decimal Revenue { get; set; }
    public required int OrderCount { get; set; }
}
