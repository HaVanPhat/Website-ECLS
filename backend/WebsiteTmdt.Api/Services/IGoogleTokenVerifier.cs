namespace WebsiteTmdt.Api.Services;

// Thông tin lấy được từ ID token của Google sau khi đã kiểm tra là thật.
// Subject là mã tài khoản Google, không đổi kể cả khi người dùng đổi email.
public record GoogleAccount(string Subject, string Email, string? Name);

// Tách thành interface để trong test thay bằng bản giả, vì test không đăng nhập Google thật được.
public interface IGoogleTokenVerifier
{
    // Trả null khi token giả, hết hạn hoặc không phải cấp cho web này.
    Task<GoogleAccount?> VerifyAsync(string idToken);
}
