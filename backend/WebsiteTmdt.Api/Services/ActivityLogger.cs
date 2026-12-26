using System.Security.Claims;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Thêm dòng nhật ký vào DbContext. Lớp này cố ý không tự gọi SaveChanges:
// nơi gọi lưu nhật ký cùng lúc với thao tác, nên hoặc có cả hai, hoặc không có gì.
public class ActivityLogger
{
    private readonly AppDbContext _db;
    // Cho biết request đang chạy là của ai, nhờ vậy các service không phải truyền Id người dùng qua lại.
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ActivityLogger(AppDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    // Người làm là người đang đăng nhập, lấy từ vé JWT.
    public void Add(ActivityAction action, int? targetId = null, string? detail = null)
    {
        var user = _httpContextAccessor.HttpContext!.User;
        var role = user.IsInRole(AppRoles.Admin) ? AccountRole.Admin
            : user.IsInRole(AppRoles.Staff) ? AccountRole.Staff
            : AccountRole.Customer;
        AddFor(int.Parse(user.FindFirstValue("sub")!), role, action, targetId, detail);
    }

    // Dùng khi đăng ký và đăng nhập, vì lúc đó request chưa có vé.
    public void AddFor(
        int userId, AccountRole role, ActivityAction action, int? targetId = null, string? detail = null)
    {
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            UserRole = role,
            Action = action,
            TargetId = targetId,
            // Cắt bớt để mô tả quá dài không làm hỏng cả thao tác chính.
            Detail = detail?.Length > ActivityLog.DetailMaxLength
                ? detail[..(ActivityLog.DetailMaxLength - 1)] + "…"
                : detail
        });
    }
}
