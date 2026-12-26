using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Nhân viên xem được mọi tài khoản. Quản trị viên còn tạo nhân viên, khóa, mở khóa, đưa khách lên và gỡ quyền nhân viên.
// Không có xóa tài khoản, vì đơn hàng, công việc và tin nhắn cũ vẫn cần biết ai đã làm.
public class AccountManagementService
{
    // Giống ProductService: tìm không phân biệt hoa thường và dấu.
    private const string SearchCollation = "Latin1_General_100_CI_AI";

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly ActivityLogger _activityLogger;

    public AccountManagementService(
        AppDbContext db, UserManager<AppUser> userManager, ActivityLogger activityLogger)
    {
        _db = db;
        _userManager = userManager;
        _activityLogger = activityLogger;
    }

    public async Task<PagedResult<AccountDto>> GetListAsync(AccountQuery query)
    {
        var staffIds = UserIdsInRole(AppRoles.Staff);
        var adminIds = UserIdsInRole(AppRoles.Admin);
        var users = _db.Users.AsQueryable();

        // Quản trị viên cũng có vai trò Staff, nên lọc nhân viên phải bỏ quản trị viên ra.
        users = query.Role switch
        {
            AccountRole.Admin => users.Where(u => adminIds.Contains(u.Id)),
            AccountRole.Staff => users.Where(u => staffIds.Contains(u.Id) && !adminIds.Contains(u.Id)),
            AccountRole.Customer => users.Where(u => !staffIds.Contains(u.Id)),
            _ => users
        };

        users = query.Status switch
        {
            AccountStatus.Locked => users.Where(u => u.LockoutEnd == AppUser.LockedForever),
            AccountStatus.Active => users.Where(u => u.LockoutEnd != AppUser.LockedForever),
            _ => users
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var keyword = query.Search.Trim();
            users = users.Where(u =>
                u.Email!.Contains(keyword)
                || EF.Functions.Collate(u.FullName, SearchCollation).Contains(keyword));
        }

        var totalItems = await users.CountAsync();

        // Tài khoản mới nhất ở trên.
        var items = await users
            .OrderByDescending(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new AccountDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                Role = adminIds.Contains(u.Id) ? AccountRole.Admin
                    : staffIds.Contains(u.Id) ? AccountRole.Staff
                    : AccountRole.Customer,
                Status = u.LockoutEnd == AppUser.LockedForever ? AccountStatus.Locked : AccountStatus.Active,
                HasPassword = u.PasswordHash != null,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<AccountDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    // Trả null khi không có tài khoản này.
    public async Task<AccountDetailDto?> GetDetailAsync(int id)
    {
        var staffIds = UserIdsInRole(AppRoles.Staff);
        var adminIds = UserIdsInRole(AppRoles.Admin);

        return await _db.Users
            .Where(u => u.Id == id)
            .Select(u => new AccountDetailDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                Role = adminIds.Contains(u.Id) ? AccountRole.Admin
                    : staffIds.Contains(u.Id) ? AccountRole.Staff
                    : AccountRole.Customer,
                Status = u.LockoutEnd == AppUser.LockedForever ? AccountStatus.Locked : AccountStatus.Active,
                HasPassword = u.PasswordHash != null,
                CreatedAt = u.CreatedAt,
                AvatarUrl = u.AvatarUrl,
                Bio = u.Bio
            })
            .SingleOrDefaultAsync();
    }

    // Tạo tài khoản nhân viên. Trả null khi email đã có người dùng, kể cả khi đó là tài khoản khách.
    public async Task<AccountDto?> CreateStaffAsync(CreateStaffAccountRequest request)
    {
        var email = request.Email.Trim();
        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = email
        };

        // Ba lần lưu trong một transaction, để không có nhân viên thiếu vai trò hoặc thiếu kênh Thông báo.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var created = await _userManager.CreateAsync(user, request.Password);
        if (created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return null;
        }

        created.ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Staff)).ThrowIfFailed();
        await AnnouncementChannel.AddMemberAsync(_db, user.Id);
        _activityLogger.Add(ActivityAction.StaffCreated, user.Id);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return new AccountDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = email,
            Role = AccountRole.Staff,
            Status = AccountStatus.Active,
            HasPassword = true,
            CreatedAt = user.CreatedAt
        };
    }

    // Đưa khách lên nhân viên: đổi vai trò, giữ nguyên tài khoản, đơn hàng cũ và sổ địa chỉ.
    public async Task<AccountChangeResult> PromoteAsync(int id, string? password)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Customer))
        {
            return AccountChangeResult.NotFound;
        }

        // Nhân viên không đăng nhập bằng Google được, nên không có mật khẩu là không vào được nữa.
        var hasPassword = await _userManager.HasPasswordAsync(user);
        if (!hasPassword && string.IsNullOrEmpty(password))
        {
            return AccountChangeResult.PasswordRequired;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        // Đã có mật khẩu thì giữ nguyên, quản trị viên không đổi được mật khẩu của người khác.
        if (!hasPassword)
        {
            (await _userManager.AddPasswordAsync(user, password!)).ThrowIfFailed();
        }

        (await _userManager.RemoveFromRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Staff)).ThrowIfFailed();
        await AnnouncementChannel.AddMemberAsync(_db, user.Id);
        _activityLogger.Add(ActivityAction.AccountPromoted, user.Id);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return AccountChangeResult.Success;
    }

    // Gỡ quyền nhân viên: tài khoản trở lại là khách, không bị xóa. Đang bị khóa thì vẫn khóa.
    public async Task<AccountChangeResult> DemoteAsync(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
        {
            return AccountChangeResult.NotFound;
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return AccountChangeResult.AdminNotAllowed;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        (await _userManager.RemoveFromRoleAsync(user, AppRoles.Staff)).ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();
        await AnnouncementChannel.RemoveMemberAsync(_db, user.Id);
        _activityLogger.Add(ActivityAction.AccountDemoted, user.Id);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return AccountChangeResult.Success;
    }

    // Khóa hoặc mở khóa khách và nhân viên. Quản trị viên luôn bị từ chối,
    // nhờ vậy không ai tự khóa mình và luôn còn người mở khóa được.
    public async Task<AccountChangeResult> SetLockedAsync(int id, bool isLocked)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
        {
            return AccountChangeResult.NotFound;
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return AccountChangeResult.AdminNotAllowed;
        }

        var wasLocked = user.LockoutEnd == AppUser.LockedForever;

        await using var transaction = await _db.Database.BeginTransactionAsync();
        // null là không khóa.
        (await _userManager.SetLockoutEndDateAsync(user, isLocked ? AppUser.LockedForever : null)).ThrowIfFailed();
        // Khóa một tài khoản đang bị khóa thì không có gì thay đổi, nên không ghi.
        if (wasLocked != isLocked)
        {
            _activityLogger.Add(isLocked ? ActivityAction.AccountLocked : ActivityAction.AccountUnlocked, user.Id);
            await _db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return AccountChangeResult.Success;
    }

    // Id của những người có một vai trò, nối bảng AspNetUserRoles với AspNetRoles.
    private IQueryable<int> UserIdsInRole(string role)
    {
        return from userRole in _db.UserRoles
            join r in _db.Roles on userRole.RoleId equals r.Id
            where r.Name == role
            select userRole.UserId;
    }
}
