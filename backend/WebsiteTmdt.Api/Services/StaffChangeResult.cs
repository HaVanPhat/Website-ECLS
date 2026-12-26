namespace WebsiteTmdt.Api.Services;

// Kết quả khi khóa, mở khóa, đưa lên hoặc gỡ quyền nhân viên, để controller chọn câu báo.
public enum StaffChangeResult
{
    Success,
    NotFound,
    AdminNotAllowed,   // Tài khoản này là quản trị viên
    PasswordRequired,  // Khách tạo tài khoản bằng Google nên chưa có mật khẩu
    MustUnlockFirst    // Đang bị khóa thì chưa gỡ quyền được
}
