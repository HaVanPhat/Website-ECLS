using System.ComponentModel.DataAnnotations;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Dtos;

// Điều kiện lọc của trang Lịch sử. Khoảng ngày là bắt buộc, các điều kiện khác để trống thì không lọc.
public class ActivityQuery : DateRangeQuery
{
    // Vai trò của người làm vào lúc làm.
    public AccountRole? Role { get; set; }
    public ActivityAction? Action { get; set; }

    // Tìm người làm theo email hoặc họ tên.
    [MaxLength(100, ErrorMessage = "Từ khóa tối đa 100 ký tự.")]
    public string? Search { get; set; }

    [Range(1, 10_000, ErrorMessage = "Số trang phải từ 1 đến 10000.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Mỗi trang chỉ được từ 1 đến 50 dòng.")]
    public int PageSize { get; set; } = 20;
}

public class ActivityDto
{
    // Không trùng nhau trong danh sách, ví dụ "log-5" hoặc "order-5". Dữ liệu lấy từ hai bảng nên Id có thể trùng.
    public required string Key { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required string UserName { get; set; }
    public required string UserEmail { get; set; }
    public required AccountRole UserRole { get; set; }
    public required ActivityAction Action { get; set; }

    // Mã của thứ bị tác động: đơn hàng, sản phẩm, danh mục, công việc hoặc tài khoản, tùy theo Action.
    public int? TargetId { get; set; }
    public string? Detail { get; set; }
}
