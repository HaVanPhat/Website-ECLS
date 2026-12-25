using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Vị trí cần đổi thành địa chỉ.
public class ReverseGeocodeQuery
{
    [Required(ErrorMessage = "Thiếu vĩ độ.")]
    [Range(-90, 90, ErrorMessage = "Vĩ độ phải từ -90 đến 90.")]
    public decimal? Latitude { get; set; }

    [Required(ErrorMessage = "Thiếu kinh độ.")]
    [Range(-180, 180, ErrorMessage = "Kinh độ phải từ -180 đến 180.")]
    public decimal? Longitude { get; set; }
}

public class ReverseGeocodeDto
{
    // Null khi không tìm được, khi đó khách tự gõ địa chỉ.
    public required string? Address { get; set; }
}
