using System.ComponentModel.DataAnnotations;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Dtos;

// Nhãn hiện trên giao diện. Khác WorkTaskStatus ở chỗ có thêm Overdue,
// được tính từ hạn chứ không lưu trong database.
public enum WorkTaskState
{
    Unseen,
    Todo,
    Overdue,
    InReview,
    Done
}

// Điều kiện lọc của trang công việc. Điều kiện nào để trống thì không lọc theo điều kiện đó.
public class WorkTaskQuery
{
    public int? AssigneeId { get; set; }
    public WorkTaskState? State { get; set; }

    [Range(1, 10_000, ErrorMessage = "Số trang phải từ 1 đến 10000.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Mỗi trang chỉ được từ 1 đến 50 việc.")]
    public int PageSize { get; set; } = 20;
}

public class WorkTaskDto
{
    public required int Id { get; set; }
    public required string Title { get; set; }
    public required string? Description { get; set; }
    public required string? AttachmentName { get; set; }
    public required string? ReportName { get; set; }
    public required int AssigneeId { get; set; }
    public required string AssigneeName { get; set; }
    public required string CreatedByName { get; set; }
    public required DateOnly DueDate { get; set; }
    public required WorkTaskState State { get; set; }

    // Nằm riêng vì một việc có thể vừa quá hạn vừa chưa xem.
    public required bool IsUnseen { get; set; }

    // Chỉ người làm và quản trị viên nhận được. Với người khác thì luôn là null.
    public required string? ReturnReason { get; set; }
    public required DateTime CreatedAt { get; set; }
}

// Người có thể được giao việc, dùng cho ô chọn.
public class AssigneeDto
{
    public required int Id { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
}

// Dùng cho cả tạo và sửa việc. Gửi bằng form thay vì JSON, vì JSON không chứa được file.
public class SaveWorkTaskRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên việc.")]
    [MaxLength(200, ErrorMessage = "Tên việc tối đa 200 ký tự.")]
    public string Title { get; set; } = "";

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Description { get; set; }

    // File ghim kèm. Lúc sửa mà bỏ trống thì giữ file cũ.
    public IFormFile? Attachment { get; set; }

    // Chỉ dùng lúc sửa: bỏ file cũ mà không thay bằng file mới.
    public bool RemoveAttachment { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn người làm.")]
    public int? AssigneeId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn hạn.")]
    public DateOnly? DueDate { get; set; }
}

public class SubmitWorkTaskRequest
{
    // File báo cáo, không bắt buộc. Nộp lại mà bỏ trống thì giữ file báo cáo cũ.
    public IFormFile? Report { get; set; }
}

public class ReturnWorkTaskRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do trả lại.")]
    [MaxLength(500, ErrorMessage = "Lý do trả lại tối đa 500 ký tự.")]
    public string Reason { get; set; } = "";
}
