namespace WebsiteTmdt.Api.Services;

// Kết quả của thao tác với công việc, để controller chọn mã HTTP và câu báo.
public enum WorkTaskResult
{
    Success,
    NotFound,
    // Việc không còn ở trạng thái cho phép làm thao tác này.
    WrongStatus,
    InvalidAssignee,
    DueDateInPast,
    FileTooLarge,
    InvalidFile
}
