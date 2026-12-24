using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Data;

// Tạo 3 vai trò và quản trị viên đầu tiên. Khác hàng mẫu, phần này cần cả khi chạy thật.
public static class AccountSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        // Lỗi giữa chừng thì hủy hết, không để lại tài khoản thiếu vai trò.
        await using var transaction = await db.Database.BeginTransactionAsync();

        foreach (var role in new[] { AppRoles.Customer, AppRoles.Staff, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                (await roleManager.CreateAsync(new IdentityRole<int>(role))).ThrowIfFailed();
            }
        }

        await CreateFirstAdminAsync(db, userManager, configuration);
        await transaction.CommitAsync();
    }

    private static async Task CreateFirstAdminAsync(
        AppDbContext db, UserManager<AppUser> userManager, IConfiguration configuration)
    {
        if ((await userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count > 0)
        {
            return;
        }

        // Lấy từ user-secrets, vì code trên GitHub ai cũng đọc được.
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = new AppUser { FullName = "Quản trị viên", Email = email, UserName = email };
        (await userManager.CreateAsync(admin, password)).ThrowIfFailed();

        // Có cả Staff để tự động làm được mọi việc của nhân viên.
        (await userManager.AddToRolesAsync(admin, [AppRoles.Staff, AppRoles.Admin])).ThrowIfFailed();

        // Nhân viên nào cũng ở trong kênh Thông báo, tin cũ không tính là chưa đọc.
        var channelId = await db.Conversations
            .Where(c => c.Type == ConversationType.Announcement)
            .Select(c => c.Id)
            .SingleAsync();
        db.ConversationMembers.Add(new ConversationMember
        {
            ConversationId = channelId,
            UserId = admin.Id,
            LastReadMessageId = await db.Messages
                .Where(m => m.ConversationId == channelId)
                .MaxAsync(m => (int?)m.Id)
        });
        await db.SaveChangesAsync();
    }
}
