using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Models;

// Đặt tên WorkTask vì C# đã có sẵn lớp Task dùng cho async.
public class WorkTask
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Title { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }

    // Người làm. Mỗi việc chỉ có một người để luôn rõ ai chịu trách nhiệm.
    public int AssigneeId { get; set; }
    public AppUser Assignee { get; set; } = null!;

    // Quản trị viên giao việc.
    public int CreatedById { get; set; }
    public AppUser CreatedBy { get; set; } = null!;

    // DateOnly vì hạn chỉ tính theo ngày, không cần giờ.
    public DateOnly DueDate { get; set; }

    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Todo;

    // Lý do của lần trả lại gần nhất, để người làm biết cần sửa gì. null là chưa bị trả lại lần nào.
    [MaxLength(500)]
    public string? ReturnReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
