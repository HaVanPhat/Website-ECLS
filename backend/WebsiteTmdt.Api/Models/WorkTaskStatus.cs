namespace WebsiteTmdt.Api.Models;

// "Quá hạn" không nằm ở đây vì được tính từ DueDate, không phải trạng thái do người dùng chọn.
public enum WorkTaskStatus
{
    Unseen,    // Chưa xem: vừa được giao hoặc bị trả lại, người làm chưa đánh dấu đã xem
    Todo,      // Chưa hoàn thành
    InReview,  // Đang kiểm tra: người làm đã gửi, chờ quản trị viên duyệt
    Done       // Đã hoàn thành: quản trị viên đã duyệt
}
