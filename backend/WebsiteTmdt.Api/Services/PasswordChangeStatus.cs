namespace WebsiteTmdt.Api.Services;

// Kết quả đổi mật khẩu. Controller đổi các giá trị này thành mã HTTP và câu báo lỗi.
public enum PasswordChangeStatus
{
    Success,
    WrongPassword,
    LockedOut
}
