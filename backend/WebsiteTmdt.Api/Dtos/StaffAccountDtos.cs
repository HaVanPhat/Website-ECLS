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
