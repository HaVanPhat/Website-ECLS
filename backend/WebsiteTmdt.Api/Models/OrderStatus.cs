namespace WebsiteTmdt.Api.Models;

// Các trạng thái của đơn hàng. Dùng enum để không gõ nhầm chữ ở nhiều nơi.
public enum OrderStatus
{
    Pending,    // Chờ xác nhận
    Confirmed,  // Đã xác nhận
    Shipping,   // Đang giao
    Completed,  // Hoàn thành
    Cancelled   // Đã hủy
}
