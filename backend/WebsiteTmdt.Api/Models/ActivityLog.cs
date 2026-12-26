using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Models;

// Một dòng nhật ký: ai đã làm gì và lúc nào. Chỉ thêm dòng mới, không sửa, không xóa.
// Đơn hàng không ghi ở đây, vì đã có OrderStatusHistory.
public class ActivityLog
{
    public const int DetailMaxLength = 500;

    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    // Vai trò lúc làm. Phải lưu lại, vì sau này người đó có thể được đổi vai trò.
    public required AccountRole UserRole { get; set; }

    public required ActivityAction Action { get; set; }

    // Mã của tài khoản, sản phẩm, danh mục hoặc công việc bị tác động, tùy theo Action.
    // Không phải khóa ngoại, vì trỏ tới nhiều bảng và danh mục có thể đã bị xóa.
    public int? TargetId { get; set; }

    // Mô tả ngắn, ví dụ "Chè xanh, 100g: tồn kho 30 → 25".
    // Không ghi mật khẩu, vé đăng nhập hay thông tin cá nhân vào đây.
    [MaxLength(DetailMaxLength)]
    public string? Detail { get; set; }
}
