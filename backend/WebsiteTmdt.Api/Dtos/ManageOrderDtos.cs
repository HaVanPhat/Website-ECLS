using System.ComponentModel.DataAnnotations;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Dtos;

// Điều kiện lọc của trang đơn hàng cho nhân viên. Phần chia trang kế thừa từ OrderQuery.
public class ManageOrderQuery : OrderQuery
{
    // Để trống là xem mọi trạng thái.
    public OrderStatus? Status { get; set; }

    // Tìm theo mã đơn, tên hoặc số điện thoại người nhận.
    [MaxLength(100, ErrorMessage = "Từ khóa tối đa 100 ký tự.")]
    public string? Search { get; set; }
}

public class ManageOrderListItemDto
{
    public required int Id { get; set; }
    public required OrderStatus Status { get; set; }
    public required string ReceiverName { get; set; }
    public required string ReceiverPhone { get; set; }
    public required decimal TotalAmount { get; set; }
    public required DateTime CreatedAt { get; set; }
}

public class ManageOrderDetailDto
{
    public required int Id { get; set; }
    public required OrderStatus Status { get; set; }

    // Người đặt, có thể khác người nhận.
    public required string CustomerName { get; set; }
    public required string? CustomerEmail { get; set; }

    public required string ReceiverName { get; set; }
    public required string ReceiverPhone { get; set; }
    public required string ReceiverAddress { get; set; }
    public required string? AddressDetail { get; set; }
    public required decimal? Latitude { get; set; }
    public required decimal? Longitude { get; set; }
    public required string? Note { get; set; }
    public required decimal Subtotal { get; set; }
    public required decimal ShippingFee { get; set; }
    public required decimal TotalAmount { get; set; }
    public required string? CancelReason { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required DateTime? CompletedAt { get; set; }

    // Bước tiếp theo hợp lệ, null khi đơn đã kết thúc. Frontend chỉ cần hiện đúng một nút này.
    public required OrderStatus? NextStatus { get; set; }
    public required bool CanCancel { get; set; }

    public required List<OrderItemDto> Items { get; set; }
    public required List<OrderStatusHistoryDto> StatusHistories { get; set; }
}

public class OrderStatusHistoryDto
{
    public required OrderStatus? FromStatus { get; set; }
    public required OrderStatus ToStatus { get; set; }
    public required string ChangedByName { get; set; }
    public required DateTime ChangedAt { get; set; }
}

// Nhân viên gửi trạng thái muốn chuyển tới, thay vì chỉ gửi "bước tiếp theo".
// Nhờ vậy hai người cùng bấm "Xác nhận" thì đơn không bị nhảy hai bước.
public class UpdateOrderStatusRequest
{
    [Required(ErrorMessage = "Vui lòng chọn trạng thái mới.")]
    public OrderStatus? Status { get; set; }
}

// Khác với khách, nhân viên bắt buộc nhập lý do.
public class StaffCancelOrderRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do hủy.")]
    [MaxLength(500, ErrorMessage = "Lý do hủy tối đa 500 ký tự.")]
    public string Reason { get; set; } = "";
}
