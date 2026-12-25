using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

public class Order
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public AppUser Customer { get; set; } = null!;

    // Lưu riêng người nhận vì có thể khác người đặt.
    [MaxLength(100)]
    public required string ReceiverName { get; set; }

    // Dùng chữ để không mất số 0 ở đầu.
    [MaxLength(20)]
    public required string ReceiverPhone { get; set; }

    [MaxLength(500)]
    public required string ReceiverAddress { get; set; }

    // Số nhà, tầng, phòng... Để riêng vì bản đồ không có, và đổi ghim thì phần này không mất.
    [MaxLength(200)]
    public string? AddressDetail { get; set; }

    // Vị trí ghim trên bản đồ, để trống khi khách chỉ gõ địa chỉ. 6 số lẻ là chính xác khoảng 10 cm.
    [Precision(9, 6)]
    public decimal? Latitude { get; set; }

    [Precision(9, 6)]
    public decimal? Longitude { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    // Tiền hàng. Báo cáo doanh thu cộng cột này, không tính phí giao hàng.
    [Precision(18, 0)]
    public decimal Subtotal { get; set; }

    // Chưa thu phí giao hàng nên hiện luôn là 0.
    [Precision(18, 0)]
    public decimal ShippingFee { get; set; }

    // Subtotal + ShippingFee, backend tự tính, không nhận từ frontend.
    [Precision(18, 0)]
    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    [MaxLength(500)]
    public string? CancelReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Chỉ có khi đơn hoàn thành, dùng để tính doanh thu theo ngày.
    public DateTime? CompletedAt { get; set; }

    // Phát hiện hai người cùng đổi trạng thái một đơn.
    [Timestamp]
    public byte[] RowVersion { get; set; } = null!;

    public List<OrderItem> Items { get; set; } = [];
    public List<OrderStatusHistory> StatusHistories { get; set; } = [];
}
