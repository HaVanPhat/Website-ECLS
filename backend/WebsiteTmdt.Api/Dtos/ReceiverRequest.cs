using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Thông tin nhận hàng khách gửi lên, dùng chung cho sổ địa chỉ và đơn hàng.
// Nhờ dùng chung nên địa chỉ nào lưu được thì cũng đặt hàng được.
public abstract class ReceiverRequest : IValidatableObject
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

    // Số nhà, tầng, phòng. Không bắt buộc.
    [MaxLength(200, ErrorMessage = "Ghi chú địa chỉ tối đa 200 ký tự.")]
    public string? AddressDetail { get; set; }

    // Vị trí ghim trên bản đồ. Để trống khi khách chỉ gõ địa chỉ.
    [Range(-90, 90, ErrorMessage = "Vĩ độ phải từ -90 đến 90.")]
    public decimal? Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Kinh độ phải từ -180 đến 180.")]
    public decimal? Longitude { get; set; }

    // Thiếu một trong hai số thì không xác định được vị trí.
    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude.HasValue != Longitude.HasValue)
        {
            yield return new ValidationResult(
                "Vị trí phải có đủ vĩ độ và kinh độ.", [nameof(Latitude), nameof(Longitude)]);
        }
    }
}
