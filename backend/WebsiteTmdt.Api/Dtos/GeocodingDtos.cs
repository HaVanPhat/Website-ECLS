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

// Địa chỉ cần tìm trên bản đồ.
public class SearchLocationQuery
{
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [MaxLength(500, ErrorMessage = "Địa chỉ tối đa 500 ký tự.")]
    public string Address { get; set; } = "";
}

public class LocationDto
{
    public required decimal Latitude { get; set; }
    public required decimal Longitude { get; set; }
}

public class SearchLocationDto
{
    // Null khi không tìm được, khi đó khách tự ghim hoặc chỉ gửi địa chỉ bằng chữ.
    public required LocationDto? Location { get; set; }
}

public class ReverseGeocodeDto
{
    // Null khi không tìm được, khi đó khách tự gõ địa chỉ.
    public required string? Address { get; set; }
}
