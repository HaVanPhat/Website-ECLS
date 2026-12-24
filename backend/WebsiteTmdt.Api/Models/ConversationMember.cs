using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Bảng ở giữa: một người ở nhiều cuộc trò chuyện, một cuộc trò chuyện có nhiều người.
// Khóa chính ghép hai cột nên một người không thể vào cùng một nhóm hai lần.
[PrimaryKey(nameof(ConversationId), nameof(UserId))]
public class ConversationMember
{
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // Tin mới nhất đã đọc, dùng để đếm tin chưa đọc.
    // Chỉ là con số để so sánh nên không đặt làm khóa ngoại.
    public int? LastReadMessageId { get; set; }
}
