namespace WebsiteTmdt.Api.Models;

// "Quá hạn" không nằm ở đây vì được tính từ DueDate, không phải trạng thái do người dùng chọn.
public enum WorkTaskStatus
{
    Todo,        // Chưa làm
    InProgress,  // Đang làm
    Done         // Hoàn thành
}
