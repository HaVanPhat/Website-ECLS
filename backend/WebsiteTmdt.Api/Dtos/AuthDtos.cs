using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Khách gửi lên khi đăng ký. Không có ô vai trò, để không ai tự đăng ký thành nhân viên.
public class RegisterRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [MaxLength(256, ErrorMessage = "Email tối đa 256 ký tự.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu tối đa 100 ký tự.")]
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = "";
}

// Trả về khi đăng nhập đúng. Frontend giữ Token và gửi kèm mỗi lần gọi API.
public class LoginResponse
{
    public required string Token { get; set; }
    public required DateTime ExpiresAt { get; set; }
    public required UserDto User { get; set; }
}

// Thông tin tài khoản trả về cho frontend. Không có mật khẩu, kể cả bản đã băm.
public class UserDto
{
    public required int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required List<string> Roles { get; set; }
}
