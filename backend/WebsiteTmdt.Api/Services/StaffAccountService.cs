using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Quản trị viên xem, tạo, khóa, mở khóa tài khoản nhân viên, đưa khách lên và gỡ quyền nhân viên.
// Không có xóa tài khoản, vì đơn hàng, công việc và tin nhắn cũ vẫn cần biết ai đã làm.
public class StaffAccountService
{
    // Giống ProductService: tìm không phân biệt hoa thường và dấu.
    private const string SearchCollation = "Latin1_General_100_CI_AI";

    private const int MaxCandidates = 10;

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public StaffAccountService(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<StaffAccountDto>> GetListAsync()
    {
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

    // Vài khách khớp từ khóa nhất, đủ để quản trị viên chọn đúng người.
    public async Task<List<StaffCandidateDto>> FindCandidatesAsync(string search)
    {
        var keyword = search.Trim();
        var customerIds = UserIdsInRole(AppRoles.Customer);

        return await _db.Users
            .Where(u => customerIds.Contains(u.Id)
                && (u.Email!.Contains(keyword)
                    || EF.Functions.Collate(u.FullName, SearchCollation).Contains(keyword)))
            .OrderBy(u => u.Email)
            .Take(MaxCandidates)
            .Select(u => new StaffCandidateDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email!,
                HasPassword = u.PasswordHash != null
            })
            .ToListAsync();
    }

    // Đưa khách lên nhân viên: đổi vai trò, giữ nguyên tài khoản, đơn hàng cũ và sổ địa chỉ.
    public async Task<StaffChangeResult> PromoteAsync(int id, string? password)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Customer))
        {
            return StaffChangeResult.NotFound;
        }

        // Nhân viên không đăng nhập bằng Google được, nên không có mật khẩu là không vào được nữa.
        var hasPassword = await _userManager.HasPasswordAsync(user);
        if (!hasPassword && string.IsNullOrEmpty(password))
        {
            return StaffChangeResult.PasswordRequired;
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
        await transaction.CommitAsync();

        return StaffChangeResult.Success;
    }

    // Gỡ quyền nhân viên: tài khoản trở lại là khách, không bị xóa.
    public async Task<StaffChangeResult> DemoteAsync(int id)
    {
        var (user, error) = await FindStaffAsync(id);
        if (user == null)
        {
            return error;
        }

        // Trang này không hiện khách, nên gỡ quyền khi đang khóa thì không còn chỗ nào để mở khóa.
        if (user.LockoutEnd == AppUser.LockedForever)
        {
            return StaffChangeResult.MustUnlockFirst;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();
        (await _userManager.RemoveFromRoleAsync(user, AppRoles.Staff)).ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();
        await AnnouncementChannel.RemoveMemberAsync(_db, user.Id);
        await transaction.CommitAsync();

        return StaffChangeResult.Success;
    }

    public async Task<StaffChangeResult> SetLockedAsync(int id, bool isLocked)
    {
        var (user, error) = await FindStaffAsync(id);
        if (user == null)
        {
            return error;
        }

        // null là không khóa.
        (await _userManager.SetLockoutEndDateAsync(user, isLocked ? AppUser.LockedForever : null)).ThrowIfFailed();
        return StaffChangeResult.Success;
    }

    // Tìm nhân viên để khóa hoặc gỡ quyền. Không tìm được thì User là null và Error cho biết vì sao.
    // Quản trị viên luôn bị từ chối, nhờ vậy không ai tự khóa mình và luôn còn người quản lý.
    private async Task<(AppUser? User, StaffChangeResult Error)> FindStaffAsync(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null || !await _userManager.IsInRoleAsync(user, AppRoles.Staff))
        {
            return (null, StaffChangeResult.NotFound);
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return (null, StaffChangeResult.AdminNotAllowed);
        }

        return (user, StaffChangeResult.Success);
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
