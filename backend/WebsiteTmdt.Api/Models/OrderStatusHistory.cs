namespace WebsiteTmdt.Api.Models;

// Ghi lại ai đổi trạng thái đơn và lúc nào. Chỉ thêm dòng mới, không sửa, không xóa.
public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // Trống ở dòng đầu tiên, vì lúc mới đặt hàng chưa có trạng thái cũ.
    public OrderStatus? FromStatus { get; set; }

    public required OrderStatus ToStatus { get; set; }

    public int ChangedById { get; set; }
    public AppUser ChangedBy { get; set; } = null!;

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
