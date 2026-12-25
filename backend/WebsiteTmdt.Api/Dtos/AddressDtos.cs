namespace WebsiteTmdt.Api.Dtos;

// Khách gửi lên khi thêm hoặc sửa địa chỉ.
public class SaveAddressRequest : ReceiverRequest;

public class AddressDto
{
    public required int Id { get; set; }
    public required string ReceiverName { get; set; }
    public required string ReceiverPhone { get; set; }
    public required string ReceiverAddress { get; set; }
    public required string? AddressDetail { get; set; }
    public required decimal? Latitude { get; set; }
    public required decimal? Longitude { get; set; }
    public required bool IsDefault { get; set; }
}
