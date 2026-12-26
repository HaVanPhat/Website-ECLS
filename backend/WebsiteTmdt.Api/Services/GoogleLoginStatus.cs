namespace WebsiteTmdt.Api.Services;

// Kết quả đăng nhập bằng Google, để controller biết trả mã lỗi nào.
public enum GoogleLoginStatus
{
    Success,
    InvalidToken,
    // Email đã có tài khoản nhưng chưa liên kết với Google: phải nhập mật khẩu của tài khoản đó.
    PasswordRequired,
    WrongPasswordOrLocked,
    StaffNotAllowed
}
