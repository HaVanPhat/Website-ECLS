using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Nhân viên nào cũng ở trong kênh Thông báo. Dùng chung cho lúc tạo quản trị viên đầu tiên và lúc tạo nhân viên.
public static class AnnouncementChannel
{
    public static async Task AddMemberAsync(AppDbContext db, int userId)
    {
        var channelId = await db.Conversations
            .Where(c => c.Type == ConversationType.Announcement)
            .Select(c => c.Id)
            .SingleAsync();
        db.ConversationMembers.Add(new ConversationMember
        {
            ConversationId = channelId,
            UserId = userId,
            // Tin gửi trước khi vào kênh không tính là chưa đọc.
            LastReadMessageId = await db.Messages
                .Where(m => m.ConversationId == channelId)
                .MaxAsync(m => (int?)m.Id)
        });
        await db.SaveChangesAsync();
    }
}
