using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Models;

// Đặt tên WorkTask vì C# đã có sẵn lớp Task dùng cho async.
public class WorkTask
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Title { get; set; }

    // Ghi chú ngắn. Nội dung dài thì nằm trong file ghim kèm.
    [MaxLength(2000)]
    public string? Description { get; set; }

    // Tên gốc của file ghim kèm, để hiển thị và đặt tên lúc tải về. null là không ghim file.
    [MaxLength(255)]
    public string? AttachmentName { get; set; }

    // Tên của file đó trên ổ đĩa, do hệ thống tự đặt. File không nằm trong database.
    [MaxLength(50)]
    public string? AttachmentStoredName { get; set; }

    // File báo cáo người làm nộp khi gửi kiểm tra, cũng gồm tên gốc và tên trên ổ đĩa.
    [MaxLength(255)]
    public string? ReportName { get; set; }

    [MaxLength(50)]
    public string? ReportStoredName { get; set; }

    // Người làm. Mỗi việc chỉ có một người để luôn rõ ai chịu trách nhiệm.
    public int AssigneeId { get; set; }
    public AppUser Assignee { get; set; } = null!;

    // Quản trị viên giao việc.
    public int CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;

    // DateOnly vì hạn chỉ tính theo ngày, không cần giờ.
    public DateOnly DueDate { get; set; }

    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Unseen;

    // Lý do của lần trả lại gần nhất, để người làm biết cần sửa gì. null là chưa bị trả lại lần nào.
    [MaxLength(500)]
    public string? ReturnReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
