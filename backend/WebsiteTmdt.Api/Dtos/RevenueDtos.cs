using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Khoảng ngày muốn xem, tính cả ngày đầu và ngày cuối, theo giờ Việt Nam.
// DateOnly là kiểu chỉ có ngày, không có giờ, viết trên địa chỉ dạng 2026-12-26.
public class RevenueQuery : IValidatableObject
{
    // Giới hạn để không ai xin một lúc hàng chục năm số liệu. 366 là đủ một năm nhuận.
    private const int MaxDays = 366;

    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    [Range(typeof(DateOnly), "2000-01-01", "2100-12-31", ErrorMessage = "Ngày bắt đầu không hợp lệ.")]
    public DateOnly? From { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
    [Range(typeof(DateOnly), "2000-01-01", "2100-12-31", ErrorMessage = "Ngày kết thúc không hợp lệ.")]
    public DateOnly? To { get; set; }

    // ASP.NET tự gọi hàm này sau khi từng ô đã hợp lệ. Dùng cho điều kiện liên quan tới hai ô.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("Ngày bắt đầu phải trước hoặc trùng ngày kết thúc.", [nameof(From)]);
        }
        else if (To!.Value.DayNumber - From!.Value.DayNumber >= MaxDays)
        {
            yield return new ValidationResult($"Chỉ xem được tối đa {MaxDays} ngày mỗi lần.", [nameof(To)]);
        }
    }
}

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
