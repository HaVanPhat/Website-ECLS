namespace WebsiteTmdt.Api.Services;

// Kết quả khi đổi ảnh đại diện, để controller chọn câu báo.
public enum AvatarChangeResult
{
    Success,
    TooLarge,
    InvalidImage
}
