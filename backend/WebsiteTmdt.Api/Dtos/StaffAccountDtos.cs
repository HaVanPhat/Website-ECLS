using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Các ô và điều kiện giống hệt lúc khách đăng ký, nên kế thừa để không viết lại.
// Tách class riêng để sau này thêm ô cho nhân viên thì form của khách không bị ảnh hưởng.
public class CreateStaffRequest : RegisterRequest;

public class StaffAccountDto
{
    public required int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }

    // Quản trị viên cũng nằm trong danh sách, nhưng không khóa được.
    public required bool IsAdmin { get; set; }
    public required bool IsLocked { get; set; }
    public required DateTime CreatedAt { get; set; }
}

// Tìm khách để đưa lên nhân viên.
public class StaffCandidateQuery
{
    [Required(ErrorMessage = "Vui lòng nhập email hoặc họ tên cần tìm.")]
    [MaxLength(100, ErrorMessage = "Từ khóa tối đa 100 ký tự.")]
    public string Search { get; set; } = "";
}

public class StaffCandidateDto
{
    public required int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }

    // false là tài khoản tạo bằng Google. Khi đó quản trị viên phải đặt mật khẩu ban đầu.
    public required bool HasPassword { get; set; }
}

public class PromoteStaffRequest
{
    // Chỉ dùng khi tài khoản chưa có mật khẩu.
    [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu tối đa 100 ký tự.")]
    public string? Password { get; set; }
}
