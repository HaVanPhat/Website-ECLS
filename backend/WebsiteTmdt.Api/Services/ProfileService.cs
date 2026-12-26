using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Người dùng xem và sửa hồ sơ của chính mình, và xem trang cá nhân của khách khác.
// Đổi mật khẩu nằm ở AuthService, vì phải cấp vé đăng nhập mới.
public class ProfileService
{
    private const int MaxPurchases = 20;

    private readonly AppDbContext _db;
    private readonly AvatarStorage _avatarStorage;
    private readonly ActivityLogger _activityLogger;

    public ProfileService(AppDbContext db, AvatarStorage avatarStorage, ActivityLogger activityLogger)
    {
        _db = db;
        _avatarStorage = avatarStorage;
        _activityLogger = activityLogger;
    }

    public async Task<ProfileDto> GetAsync(int userId)
    {
        return await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => new ProfileDto
            {
                FullName = u.FullName,
                Email = u.Email!,
                AvatarUrl = u.AvatarUrl,
                Bio = u.Bio,
                ShowPurchases = u.ShowPurchases,
                HasPassword = u.PasswordHash != null,
                CreatedAt = u.CreatedAt
            })
            .SingleAsync();
    }

    // Trang cá nhân mà người khác xem. Trả null khi không có, đang bị khóa, hoặc không phải tài khoản khách.
    public async Task<PublicProfileDto?> GetPublicAsync(int userId)
    {
        var customerIds = from userRole in _db.UserRoles
            join role in _db.Roles on userRole.RoleId equals role.Id
            where role.Name == AppRoles.Customer
            select userRole.UserId;

        var user = await _db.Users
            .Where(u => u.Id == userId && customerIds.Contains(u.Id) && u.LockoutEnd != AppUser.LockedForever)
            .Select(u => new { u.FullName, u.Email, u.AvatarUrl, u.Bio, u.CreatedAt, u.ShowPurchases })
            .SingleOrDefaultAsync();
        if (user == null)
        {
            return null;
        }

        return new PublicProfileDto
        {
            Id = userId,
            // Tài khoản Google không đặt tên thì họ tên chính là email, mà email thì không được hiện cho người khác.
            FullName = user.FullName == user.Email ? "Khách hàng" : user.FullName,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            JoinedOn = VietnamTime.ToDate(user.CreatedAt),
            // Đang tắt thì không đọc đơn hàng luôn, không phải đọc rồi để giao diện giấu đi.
            Purchases = user.ShowPurchases ? await GetPurchasesAsync(userId) : null
        };
    }

    // Các sản phẩm trong đơn đã hoàn thành, mỗi sản phẩm một dòng, mua gần nhất ở trên.
    private async Task<List<PurchasedProductDto>> GetPurchasesAsync(int userId)
    {
        // Sản phẩm đã ngừng bán thì bỏ qua, giống trang danh sách sản phẩm.
        var products = await _db.OrderItems
            .Where(i => i.Order.CustomerId == userId
                && i.Order.Status == OrderStatus.Completed
                && !i.ProductVariant.Product.IsHidden
                && i.ProductVariant.Product.Variants.Any(v => !v.IsHidden))
            .GroupBy(i => new
            {
                i.ProductVariant.ProductId,
                i.ProductVariant.Product.Name,
                i.ProductVariant.Product.ImageUrl
            })
            .Select(g => new { g.Key, LastBoughtAt = g.Max(i => i.Order.CreatedAt) })
            .OrderByDescending(p => p.LastBoughtAt)
            .Take(MaxPurchases)
            .ToListAsync();

        return products.Select(p => new PurchasedProductDto
        {
            ProductId = p.Key.ProductId,
            Name = p.Key.Name,
            ImageUrl = p.Key.ImageUrl,
            PurchasedOn = VietnamTime.ToDate(p.LastBoughtAt)
        }).ToList();
    }

    public async Task UpdateAsync(int userId, UpdateProfileRequest request)
    {
        var user = await _db.Users.SingleAsync(u => u.Id == userId);
        var newName = request.FullName.Trim();
        // Để trống thì lưu null, để chỉ có một cách ghi "chưa có giới thiệu".
        var newBio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();

        // Nhật ký chỉ ghi mục nào đã đổi, không chép nội dung vì đó là thông tin cá nhân.
        var changes = new List<string>();
        if (user.FullName != newName)
        {
            changes.Add("Họ tên");
        }

        if (user.Bio != newBio)
        {
            changes.Add("Giới thiệu");
        }

        if (user.ShowPurchases != request.ShowPurchases)
        {
            changes.Add(request.ShowPurchases ? "Hiện sản phẩm đã mua" : "Ẩn sản phẩm đã mua");
        }

        // Bấm lưu mà không đổi gì thì không có gì để ghi.
        if (changes.Count == 0)
        {
            return;
        }

        user.FullName = newName;
        user.Bio = newBio;
        user.ShowPurchases = request.ShowPurchases;
        _activityLogger.Add(ActivityAction.ProfileUpdated, detail: string.Join(", ", changes));
        await _db.SaveChangesAsync();
    }

    // Mỗi tài khoản có một ảnh, nên tải ảnh mới là thay ảnh cũ.
    public async Task<AvatarChangeResult> UpdateAvatarAsync(int userId, IFormFile file)
    {
        if (file.Length > ImageStorage.MaxMegabytes * 1024 * 1024)
        {
            return AvatarChangeResult.TooLarge;
        }

        var newAvatarUrl = await _avatarStorage.SaveAsync(file);
        if (newAvatarUrl == null)
        {
            return AvatarChangeResult.InvalidImage;
        }

        await SaveAvatarUrlAsync(userId, newAvatarUrl, "Đổi ảnh");
        return AvatarChangeResult.Success;
    }

    public async Task RemoveAvatarAsync(int userId)
    {
        await SaveAvatarUrlAsync(userId, null, "Gỡ ảnh");
    }

    private async Task SaveAvatarUrlAsync(int userId, string? newAvatarUrl, string detail)
    {
        var user = await _db.Users.SingleAsync(u => u.Id == userId);
        var oldAvatarUrl = user.AvatarUrl;
        // Chưa có ảnh mà bấm gỡ thì không có gì để làm.
        if (oldAvatarUrl == newAvatarUrl)
        {
            return;
        }

        user.AvatarUrl = newAvatarUrl;
        _activityLogger.Add(ActivityAction.AvatarChanged, detail: detail);
        await _db.SaveChangesAsync();

        // Xóa file cũ sau cùng: nếu lưu database bị lỗi thì tài khoản vẫn còn ảnh cũ.
        _avatarStorage.Delete(oldAvatarUrl);
    }
}
