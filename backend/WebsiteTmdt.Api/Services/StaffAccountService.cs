using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Quản trị viên xem, tạo, khóa và mở khóa tài khoản nhân viên. Không có xóa,
// vì đơn hàng, công việc và tin nhắn cũ vẫn cần biết ai đã làm.
public class StaffAccountService
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public StaffAccountService(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<StaffAccountDto>> GetListAsync()
    {
        // Id của những người có một vai trò, nối bảng AspNetUserRoles với AspNetRoles.
        IQueryable<int> UserIdsInRole(string role) =>
            from userRole in _db.UserRoles
            join r in _db.Roles on userRole.RoleId equals r.Id
            where r.Name == role
            select userRole.UserId;

        var staffIds = UserIdsInRole(AppRoles.Staff);
        var adminIds = UserIdsInRole(AppRoles.Admin);

        return await _db.Users
            .Where(u => staffIds.Contains(u.Id))
            .OrderBy(u => u.Id)
            .Select(u => new StaffAccountDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                IsAdmin = adminIds.Contains(u.Id),
                IsLocked = u.LockoutEnd == AppUser.LockedForever,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();
    }

    // Trả null khi email đã có người dùng, kể cả khi đó là tài khoản khách.
    public async Task<StaffAccountDto?> CreateAsync(CreateStaffRequest request)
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

        await transaction.CommitAsync();

        return new StaffAccountDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = email,
            IsAdmin = false,
            IsLocked = false,
            CreatedAt = user.CreatedAt
        };
    }

    // Conflict nghĩa là tài khoản này là quản trị viên. Không khóa quản trị viên nào,
    // nhờ vậy không ai tự khóa mình và luôn còn người gỡ khóa được.
    public async Task<ServiceResult> SetLockedAsync(int id, bool isLocked)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        // Chỉ quản lý nhân viên. Tài khoản khách coi như không tìm thấy.
        if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
        {
            return ServiceResult.NotFound;
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return ServiceResult.Conflict;
        }

        // null là không khóa.
        (await _userManager.SetLockoutEndDateAsync(user, isLocked ? AppUser.LockedForever : null)).ThrowIfFailed();
        return ServiceResult.Success;
    }
}
