using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Khách gửi lên khi thêm hoặc sửa địa chỉ. Giới hạn giống hệt lúc đặt hàng,
// để địa chỉ nào lưu được thì cũng đặt hàng được.
public class SaveAddressRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [MaxLength(100, ErrorMessage = "Tên người nhận tối đa 100 ký tự.")]
    public string ReceiverName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0[0-9]{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10 hoặc 11 chữ số.")]
    public string ReceiverPhone { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng.")]
    [MaxLength(500, ErrorMessage = "Địa chỉ tối đa 500 ký tự.")]
    public string ReceiverAddress { get; set; } = "";
}

public class AddressDto
{
    public required int Id { get; set; }
    public required string ReceiverName { get; set; }
    public required string ReceiverPhone { get; set; }
    public required string ReceiverAddress { get; set; }
    public required bool IsDefault { get; set; }
}
