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

    // Chỉ lưu đường dẫn, file ảnh không nằm trong database. null là chưa có ảnh đại diện.
    [MaxLength(500)]
    public string? AvatarUrl { get; set; }

    // Vài dòng tự giới thiệu, hiện ở trang cá nhân.
    [MaxLength(300)]
    public string? Bio { get; set; }

    // Chủ tài khoản tự bật trong Cài đặt. Mặc định tắt, nên không ai bị lộ đơn mua mà không biết.
    public bool ShowPurchases { get; set; }

    // Lưu giờ UTC để không phụ thuộc múi giờ của máy chủ.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
