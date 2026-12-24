using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Index giúp tải tin nhắn của một cuộc trò chuyện nhanh hơn, giống mục lục của cuốn sách.
[Index(nameof(ConversationId), nameof(Id))]
public class Message
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public int SenderId { get; set; }
    public AppUser Sender { get; set; } = null!;

    [MaxLength(2000)]
    public required string Content { get; set; }

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
