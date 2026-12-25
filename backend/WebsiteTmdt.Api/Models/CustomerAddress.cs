using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Một địa chỉ trong sổ địa chỉ của khách.
// Đơn hàng không trỏ tới bảng này mà chép lại nội dung, nên sửa hay xóa ở đây không làm đổi đơn cũ.
public class CustomerAddress
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public AppUser Customer { get; set; } = null!;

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

    // Địa chỉ được chọn sẵn khi đặt hàng. Mỗi khách chỉ có một, database cũng chặn điều này.
    public bool IsDefault { get; set; }
}
