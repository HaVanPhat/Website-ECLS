using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Đọc lịch sử hoạt động từ hai bảng: ActivityLogs và OrderStatusHistories.
// Lịch sử đơn hàng đã có sẵn nên không ghi lại lần nữa vào ActivityLogs.
public class ActivityService
{
    // Giống ProductService: tìm không phân biệt hoa thường và dấu.
    private const string SearchCollation = "Latin1_General_100_CI_AI";

    private readonly AppDbContext _db;

    public ActivityService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ActivityDto>> GetListAsync(ActivityQuery query)
    {
        // Bước 1: mỗi bảng tự lọc, rồi chỉ lấy Id và thời gian để ghép thành một danh sách.
        // Concat thành UNION ALL trong SQL, nên SQL Server lo cả việc sắp xếp và chia trang.
        var rows = FilterLogs(query)
            .Select(l => new { IsOrder = false, l.Id, l.CreatedAt })
            .Concat(FilterOrderHistories(query)
                .Select(h => new { IsOrder = true, h.Id, CreatedAt = h.ChangedAt }));

        var totalItems = await rows.CountAsync();

        // Mới nhất ở trên. Thêm IsOrder và Id để hai dòng cùng thời điểm không đổi chỗ giữa các trang.
        var pageRows = await rows
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.IsOrder)
            .ThenByDescending(r => r.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // Bước 2: lấy đầy đủ thông tin của riêng các dòng trong trang này.
        var logs = await GetLogsAsync(pageRows.Where(r => !r.IsOrder).Select(r => r.Id).ToList());
        var orderHistories = await GetOrderHistoriesAsync(pageRows.Where(r => r.IsOrder).Select(r => r.Id).ToList());

        return new PagedResult<ActivityDto>
        {
            Items = pageRows.Select(r => r.IsOrder ? orderHistories[r.Id] : logs[r.Id]).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    private IQueryable<ActivityLog> FilterLogs(ActivityQuery query)
    {
        var (start, end) = GetUtcRange(query);
        var logs = _db.ActivityLogs.Where(l => l.CreatedAt >= start && l.CreatedAt < end);

        if (query.Role != null)
        {
            logs = logs.Where(l => l.UserRole == query.Role);
        }

        if (query.Action != null)
        {
            logs = logs.Where(l => l.Action == query.Action);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var userIds = FindUserIds(query.Search);
            logs = logs.Where(l => userIds.Contains(l.UserId));
        }

        return logs;
    }

    private IQueryable<OrderStatusHistory> FilterOrderHistories(ActivityQuery query)
    {
        var (start, end) = GetUtcRange(query);
        var histories = _db.OrderStatusHistories.Where(h => h.ChangedAt >= start && h.ChangedAt < end);

        // Bảng này không lưu vai trò, nhưng suy ra được: người đổi là chủ đơn thì đó là khách.
        // Người khác thì chỉ có thể là nhân viên hoặc quản trị viên.
        var adminIds = AdminIds();
        histories = query.Role switch
        {
            AccountRole.Customer => histories.Where(h => h.ChangedById == h.Order.CustomerId),
            AccountRole.Admin => histories.Where(h =>
                h.ChangedById != h.Order.CustomerId && adminIds.Contains(h.ChangedById)),
            AccountRole.Staff => histories.Where(h =>
                h.ChangedById != h.Order.CustomerId && !adminIds.Contains(h.ChangedById)),
            _ => histories
        };

        if (query.Action != null)
        {
            // Hành động không thuộc về đơn hàng thì status là null và không khớp dòng nào.
            var status = ToOrderStatus(query.Action.Value);
            histories = histories.Where(h => h.ToStatus == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var userIds = FindUserIds(query.Search);
            histories = histories.Where(h => userIds.Contains(h.ChangedById));
        }

        return histories;
    }

    private async Task<Dictionary<int, ActivityDto>> GetLogsAsync(List<int> ids)
    {
        var logs = await _db.ActivityLogs
            .Where(l => ids.Contains(l.Id))
            .Select(l => new
            {
                l.Id,
                Dto = new ActivityDto
                {
                    Key = "log-" + l.Id,
                    CreatedAt = l.CreatedAt,
                    UserName = l.User.FullName,
                    UserEmail = l.User.Email!,
                    UserRole = l.UserRole,
                    Action = l.Action,
                    TargetId = l.TargetId,
                    Detail = l.Detail
                }
            })
            .ToDictionaryAsync(l => l.Id, l => l.Dto);

        // Nhật ký chỉ lưu mã tài khoản, không chép tên và email. Tới lúc xem mới tra ra.
        var accountLogs = logs.Values.Where(l => IsAccountChange(l.Action)).ToList();
        var accountIds = accountLogs.Select(l => l.TargetId).ToList();
        var accounts = await _db.Users
            .Where(u => accountIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FullName} ({u.Email})");
        foreach (var log in accountLogs)
        {
            log.Detail = accounts[log.TargetId!.Value];
        }

        return logs;
    }

    private async Task<Dictionary<int, ActivityDto>> GetOrderHistoriesAsync(List<int> ids)
    {
        var adminIds = AdminIds();
        var histories = await _db.OrderStatusHistories
            .Where(h => ids.Contains(h.Id))
            .Select(h => new
            {
                h.Id,
                h.ChangedAt,
                h.OrderId,
                h.ToStatus,
                UserName = h.ChangedBy.FullName,
                UserEmail = h.ChangedBy.Email!,
                IsCustomer = h.ChangedById == h.Order.CustomerId,
                IsAdmin = adminIds.Contains(h.ChangedById)
            })
            .ToListAsync();

        return histories.ToDictionary(h => h.Id, h => new ActivityDto
        {
            Key = "order-" + h.Id,
            CreatedAt = h.ChangedAt,
            UserName = h.UserName,
            UserEmail = h.UserEmail,
            UserRole = h.IsCustomer ? AccountRole.Customer : h.IsAdmin ? AccountRole.Admin : AccountRole.Staff,
            Action = ToAction(h.ToStatus),
            TargetId = h.OrderId
        });
    }

    private static (DateTime Start, DateTime End) GetUtcRange(ActivityQuery query)
    {
        return (VietnamTime.StartOfDayUtc(query.From!.Value), VietnamTime.StartOfDayUtc(query.To!.Value.AddDays(1)));
    }

    private IQueryable<int> FindUserIds(string search)
    {
        var keyword = search.Trim();
        return _db.Users
            .Where(u => u.Email!.Contains(keyword)
                || EF.Functions.Collate(u.FullName, SearchCollation).Contains(keyword))
            .Select(u => u.Id);
    }

    private IQueryable<int> AdminIds()
    {
        return from userRole in _db.UserRoles
            join role in _db.Roles on userRole.RoleId equals role.Id
            where role.Name == AppRoles.Admin
            select userRole.UserId;
    }

    private static bool IsAccountChange(ActivityAction action)
    {
        return action is ActivityAction.StaffCreated
            or ActivityAction.AccountLocked
            or ActivityAction.AccountUnlocked
            or ActivityAction.AccountPromoted
            or ActivityAction.AccountDemoted;
    }

    private static OrderStatus? ToOrderStatus(ActivityAction action)
    {
        return action switch
        {
            ActivityAction.OrderPlaced => OrderStatus.Pending,
            ActivityAction.OrderConfirmed => OrderStatus.Confirmed,
            ActivityAction.OrderShipping => OrderStatus.Shipping,
            ActivityAction.OrderCompleted => OrderStatus.Completed,
            ActivityAction.OrderCancelled => OrderStatus.Cancelled,
            _ => null
        };
    }

    private static ActivityAction ToAction(OrderStatus status)
    {
        return status switch
        {
            OrderStatus.Pending => ActivityAction.OrderPlaced,
            OrderStatus.Confirmed => ActivityAction.OrderConfirmed,
            OrderStatus.Shipping => ActivityAction.OrderShipping,
            OrderStatus.Completed => ActivityAction.OrderCompleted,
            OrderStatus.Cancelled => ActivityAction.OrderCancelled,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Chưa có hành động cho trạng thái này.")
        };
    }
}
