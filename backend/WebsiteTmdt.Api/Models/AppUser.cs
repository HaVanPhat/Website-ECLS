using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WebsiteTmdt.Api.Models;

// Kế thừa IdentityUser để có sẵn Email, PasswordHash, LockoutEnd...
// <int> vì mặc định Identity dùng Id kiểu chuỗi, dài và khó đọc.
public class AppUser : IdentityUser<int>
{
    // Quản trị viên khóa thì LockoutEnd nhận giá trị này, là ngày cuối cùng C# ghi được, tức là khóa vô thời hạn.
    // Nhờ vậy phân biệt được với khóa tạm 5 phút do nhập sai mật khẩu.
    public static readonly DateTimeOffset LockedForever = DateTimeOffset.MaxValue;

    [MaxLength(100)]
    public required string FullName { get; set; }

    // Lưu giờ UTC để không phụ thuộc múi giờ của máy chủ.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
