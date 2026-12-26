namespace WebsiteTmdt.Api.Models;

// Vai trò hiện trên trang quản trị, mỗi tài khoản đúng một giá trị.
// Trong bảng AspNetUserRoles, quản trị viên có cả hai vai trò Staff và Admin, ở đây tính là Admin.
public enum AccountRole
{
    Customer,
    Staff,
    Admin
}
