namespace WebsiteTmdt.Api.Services;

// Kết quả khi khóa, mở khóa, đưa lên hoặc gỡ quyền một tài khoản, để controller chọn câu báo.
public enum AccountChangeResult
{
    Success,
    NotFound,
    AdminNotAllowed,  // Tài khoản này là quản trị viên
    PasswordRequired  // Khách tạo tài khoản bằng Google nên chưa có mật khẩu
}
