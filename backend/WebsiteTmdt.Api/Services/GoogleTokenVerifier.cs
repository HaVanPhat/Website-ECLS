using Google.Apis.Auth;

namespace WebsiteTmdt.Api.Services;

public class GoogleTokenVerifier : IGoogleTokenVerifier
{
    private readonly IConfiguration _configuration;

    public GoogleTokenVerifier(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<GoogleAccount?> VerifyAsync(string idToken)
    {
        // Thiếu Client ID thì thư viện bỏ qua bước xem token cấp cho web nào,
        // nên phải từ chối luôn, nếu không token của web khác cũng dùng được ở đây.
        var clientId = _configuration["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return null;
        }

        try
        {
            // Kiểm tra chữ ký của Google, hạn dùng và đúng Client ID của web này.
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken, new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });

            // Email chưa được Google xác minh thì chưa chắc là của người đang đăng nhập.
            return payload.EmailVerified && !string.IsNullOrWhiteSpace(payload.Email)
                ? new GoogleAccount(payload.Subject, payload.Email, payload.Name)
                : null;
        }
        catch (InvalidJwtException)
        {
            return null;
        }
    }
}
