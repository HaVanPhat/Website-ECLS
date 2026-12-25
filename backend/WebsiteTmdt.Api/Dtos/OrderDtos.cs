using System.ComponentModel.DataAnnotations;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Dtos;

// Khách gửi lên khi đặt hàng. Không có ô giá hay tổng tiền: backend tự tính từ database.
public class CreateOrderRequest : ReceiverRequest
{
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Giỏ hàng đang trống.")]
    [MinLength(1, ErrorMessage = "Giỏ hàng đang trống.")]
    [MaxLength(50, ErrorMessage = "Mỗi đơn tối đa 50 dòng hàng.")]
    public List<CreateOrderItemRequest> Items { get; set; } = [];

    // Chặn trường hợp danh sách có phần tử nhưng phần tử đó là null.
    public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Giữ lại phần kiểm tra vị trí của lớp cha.
        foreach (var result in base.Validate(validationContext))
        {
            yield return result;
        }

        if (Items.Any(i => i == null))
        {
            yield return new ValidationResult("Dòng hàng không được để trống.", [nameof(Items)]);
        }
    }
}

public class CreateOrderItemRequest
{
    [Required(ErrorMessage = "Thiếu mã phân loại.")]
    public int? ProductVariantId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số lượng.")]
    [Range(1, 1000, ErrorMessage = "Số lượng phải từ 1 đến 1000.")]
    public int? Quantity { get; set; }
}

// Khách có thể bỏ trống lý do hủy.
public class CancelOrderRequest
{
    [MaxLength(500, ErrorMessage = "Lý do hủy tối đa 500 ký tự.")]
    public string? Reason { get; set; }
}

public class OrderQuery
{
    [Range(1, 10_000, ErrorMessage = "Số trang phải từ 1 đến 10000.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Mỗi trang chỉ được từ 1 đến 50 đơn.")]
    public int PageSize { get; set; } = 10;
}

// Một dòng trong trang "Đơn hàng của tôi".
public class OrderListItemDto
{
    public required int Id { get; set; }
    public required OrderStatus Status { get; set; }
    public required decimal TotalAmount { get; set; }
    public required DateTime CreatedAt { get; set; }

    // Để khách nhận ra đơn qua tên hàng thay vì mã đơn.
    public required List<OrderItemSummaryDto> Items { get; set; }
}

// Bản rút gọn của OrderItemDto, chỉ đủ để hiện "2 gói Chè xanh, 100g".
public class OrderItemSummaryDto
{
    public required string ProductName { get; set; }
    public required string VariantName { get; set; }
    public required string Unit { get; set; }
    public required int Quantity { get; set; }
}

public class OrderDetailDto
{
    public required int Id { get; set; }
    public required OrderStatus Status { get; set; }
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

    // Để frontend biết có hiện nút "Hủy đơn" không, khỏi viết lại quy tắc ở hai nơi.
    public required bool CanCancel { get; set; }

    public required List<OrderItemDto> Items { get; set; }
}

// Một dòng hàng trong đơn, dùng chung cho trang của khách và của nhân viên.
public class OrderItemDto
{
    public required int ProductId { get; set; }
    public required int ProductVariantId { get; set; }
    public required string ProductName { get; set; }
    public required string VariantName { get; set; }
    public required string Unit { get; set; }
    public required string? ImageUrl { get; set; }

    // Giá lúc mua, không phải giá hiện tại.
    public required decimal UnitPrice { get; set; }
    public required int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}
