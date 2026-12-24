using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Models;

// Cả ba loại chat dùng chung bảng này, nên phần gửi và đọc tin chỉ phải viết một lần.
public class Conversation
{
    public int Id { get; set; }

    public ConversationType Type { get; set; }

    // Trống với chat riêng, vì khi đó giao diện hiện tên người kia.
    [MaxLength(100)]
    public string? Name { get; set; }

    // Người được đổi tên và xóa nhóm. Trống với kênh Thông báo.
    public int? CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }

    // Chỉ dùng cho chat riêng: Id hai người, số nhỏ trước, ví dụ "3_8".
    // Không cho trùng nên mỗi cặp chỉ có một cuộc trò chuyện.
    [MaxLength(30)]
    public string? DirectKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ConversationMember> Members { get; set; } = [];
    public List<Message> Messages { get; set; } = [];
}
