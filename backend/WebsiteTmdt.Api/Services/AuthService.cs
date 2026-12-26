using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Logic tài khoản. Việc băm và so mật khẩu giao cho UserManager của Identity, không tự viết.
public class AuthService
{
    // Tên nơi cấp vé, ghi vào vé lúc tạo và được đối chiếu lại lúc kiểm tra.
    public const string TokenIssuer = "WebsiteTmdt";

    // Tên của SecurityStamp trong vé.
    public const string StampClaim = "stamp";

    private const int TokenHours = 8;

    // Tên ghi vào cột LoginProvider của bảng AspNetUserLogins.
    private const string GoogleProvider = "Google";

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IGoogleTokenVerifier _googleTokenVerifier;
    private readonly ActivityLogger _activityLogger;

    public AuthService(
        AppDbContext db,
        UserManager<AppUser> userManager,
        IConfiguration configuration,
        IGoogleTokenVerifier googleTokenVerifier,
        ActivityLogger activityLogger)
    {
        _db = db;
        _userManager = userManager;
        _configuration = configuration;
        _googleTokenVerifier = googleTokenVerifier;
        _activityLogger = activityLogger;
    }

    // Trả null khi email đã có người dùng.
    public async Task<UserDto?> RegisterCustomerAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new AppUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = email
        };

        // Tạo tài khoản và gán vai trò là hai lần lưu. Gộp vào một transaction
        // để không bao giờ có tài khoản thiếu vai trò.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var created = await _userManager.CreateAsync(user, request.Password);
        if (created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return null;
        }

        created.ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();
        _activityLogger.AddFor(user.Id, AccountRole.Customer, ActivityAction.Registered);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = email,
            Roles = [AppRoles.Customer]
        };
    }

    // Trả null khi sai email, sai mật khẩu hoặc tài khoản đang bị khóa.
    // Không nói rõ là lý do nào, để người lạ không dò được email nào đã đăng ký.
    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user == null || !await CheckPasswordAsync(user, request.Password))
        {
            return null;
        }

        return await CreateLoginResponseAsync(user);
    }

    // LoginResponse chỉ có khi kết quả là Success.
    public async Task<(GoogleLoginStatus Status, LoginResponse? Response)> LoginWithGoogleAsync(GoogleLoginRequest request)
    {
        var google = await _googleTokenVerifier.VerifyAsync(request.IdToken);
        if (google == null)
        {
            return (GoogleLoginStatus.InvalidToken, null);
        }

        // Tìm theo mã tài khoản Google trước, vì email có thể đổi còn mã này thì không.
        var linkedUser = await _userManager.FindByLoginAsync(GoogleProvider, google.Subject);
        var user = linkedUser ?? await _userManager.FindByEmailAsync(google.Email);

        if (user == null)
        {
            user = await CreateGoogleCustomerAsync(google);
            return (GoogleLoginStatus.Success, await CreateLoginResponseAsync(user));
        }

        // Tài khoản nhiều quyền chỉ vào bằng mật khẩu, để mất tài khoản Google không kéo theo mất trang quản trị.
        if (await _userManager.IsInRoleAsync(user, AppRoles.Staff))
        {
            return (GoogleLoginStatus.StaffNotAllowed, null);
        }

        if (linkedUser == null)
        {
            // Lúc đăng ký web không xác minh email, nên tài khoản trùng email có thể do người khác tạo.
            // Vì vậy không tự liên kết, mà đòi mật khẩu để chắc là cùng một người.
            if (string.IsNullOrEmpty(request.Password))
            {
                return (GoogleLoginStatus.PasswordRequired, null);
            }

            if (!await CheckPasswordAsync(user, request.Password))
            {
                return (GoogleLoginStatus.WrongPasswordOrLocked, null);
            }

            await LinkGoogleAsync(user, google);
        }
        else if (await _userManager.IsLockedOutAsync(user))
        {
            return (GoogleLoginStatus.WrongPasswordOrLocked, null);
        }

        return (GoogleLoginStatus.Success, await CreateLoginResponseAsync(user));
    }

    // Tài khoản tạo bằng Google không có mật khẩu, và luôn là khách hàng.
    private async Task<AppUser> CreateGoogleCustomerAsync(GoogleAccount google)
    {
        // Có tài khoản Google không đặt tên, khi đó dùng tạm email. Cột FullName chỉ chứa 100 ký tự.
        var fullName = string.IsNullOrWhiteSpace(google.Name) ? google.Email : google.Name.Trim();
        var user = new AppUser
        {
            FullName = fullName.Length > 100 ? fullName[..100] : fullName,
            Email = google.Email,
            UserName = google.Email
        };

        // Ba lần lưu trong một transaction, để không có tài khoản thiếu vai trò hoặc thiếu liên kết Google.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        (await _userManager.CreateAsync(user)).ThrowIfFailed();
        (await _userManager.AddToRoleAsync(user, AppRoles.Customer)).ThrowIfFailed();
        await LinkGoogleAsync(user, google);
        _activityLogger.AddFor(user.Id, AccountRole.Customer, ActivityAction.Registered);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return user;
    }

    // Thêm một dòng vào bảng AspNetUserLogins.
    private async Task LinkGoogleAsync(AppUser user, GoogleAccount google)
    {
        var login = new UserLoginInfo(GoogleProvider, google.Subject, GoogleProvider);
        (await _userManager.AddLoginAsync(user, login)).ThrowIfFailed();
    }

    // Trả false khi sai mật khẩu hoặc tài khoản đang bị khóa.
    private async Task<bool> CheckPasswordAsync(AppUser user, string password)
    {
        if (await _userManager.IsLockedOutAsync(user))
        {
            return false;
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            // Đếm số lần sai, đủ số lần cài trong Program.cs thì Identity tự khóa tạm.
            await _userManager.AccessFailedAsync(user);
            return false;
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return true;
    }

    // Mọi cách đăng nhập thành công đều đi qua đây, nên ghi nhật ký ở đây là đủ.
    private async Task<LoginResponse> CreateLoginResponseAsync(AppUser user)
    {
        var response = await IssueTokenAsync(user);
        var roles = response.User.Roles;
        var role = roles.Contains(AppRoles.Admin) ? AccountRole.Admin
            : roles.Contains(AppRoles.Staff) ? AccountRole.Staff
            : AccountRole.Customer;
        _activityLogger.AddFor(user.Id, role, ActivityAction.LoggedIn);
        await _db.SaveChangesAsync();

        return response;
    }

    // Cấp vé mới mà không ghi nhật ký. Đổi mật khẩu cũng dùng, vì đó không phải là một lần đăng nhập.
    private async Task<LoginResponse> IssueTokenAsync(AppUser user)
    {
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var expiresAt = DateTime.UtcNow.AddHours(TokenHours);
        return new LoginResponse
        {
            Token = CreateToken(user, roles, expiresAt),
            ExpiresAt = expiresAt,
            User = new UserDto { Id = user.Id, FullName = user.FullName, Email = user.Email!, Roles = roles }
        };
    }

    // LoginResponse chỉ có khi kết quả là Success.
    public async Task<(PasswordChangeStatus Status, LoginResponse? Response)> ChangePasswordAsync(
        int userId, ChangePasswordRequest request)
    {
        var user = await _db.Users.SingleAsync(u => u.Id == userId);
        var hasPassword = await _userManager.HasPasswordAsync(user);

        // Đang đăng nhập vẫn phải nhập mật khẩu hiện tại, phòng khi người khác dùng máy chưa đăng xuất.
        if (hasPassword && !await CheckPasswordAsync(user, request.CurrentPassword ?? ""))
        {
            var isLockedOut = await _userManager.IsLockedOutAsync(user);
            return (isLockedOut ? PasswordChangeStatus.LockedOut : PasswordChangeStatus.WrongPassword, null);
        }

        // Identity lưu mật khẩu mới và tự đổi SecurityStamp, nhờ vậy mọi vé cũ hết dùng được.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var result = hasPassword
            ? await _userManager.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword)
            : await _userManager.AddPasswordAsync(user, request.NewPassword);
        result.ThrowIfFailed();
        _activityLogger.Add(hasPassword ? ActivityAction.PasswordChanged : ActivityAction.PasswordSet);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (PasswordChangeStatus.Success, await IssueTokenAsync(user));
    }

    // Vé có hạn 8 giờ và ghi vai trò lúc đăng nhập, nên phải xem lại database:
    // người vừa bị khóa, bị đổi vai trò hoặc vừa đổi mật khẩu không dùng tiếp vé cũ được, phải đăng nhập lại.
    // Khóa tạm 5 phút không tính: người lạ cố ý gõ sai mật khẩu không làm chủ tài khoản bị thoát ra.
    public async Task<bool> CanUseTokenAsync(int userId, string? tokenStamp, IEnumerable<string> tokenRoles)
    {
        var currentRoles = await _db.Users
            .Where(u => u.Id == userId && u.SecurityStamp == tokenStamp && u.LockoutEnd != AppUser.LockedForever)
            .Select(u => (
                from userRole in _db.UserRoles
                join role in _db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == u.Id
                select role.Name!).ToList())
            .SingleOrDefaultAsync();

        // So như hai tập hợp, vì thứ tự vai trò không quan trọng.
        return currentRoles != null && currentRoles.ToHashSet().SetEquals(tokenRoles);
    }

    // Khóa bí mật dùng cho cả lúc ký vé và lúc kiểm tra vé, nên đọc ở một chỗ.
    public static SymmetricSecurityKey GetSigningKey(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Chưa có Jwt:Key. Hãy đặt một chuỗi ngẫu nhiên dài ít nhất 32 ký tự bằng lệnh dotnet user-secrets set.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    // Vé chỉ được ký để chống sửa, không được mã hóa: ai cầm vé cũng đọc được nội dung.
    // Vì vậy chỉ ghi Id, vai trò và SecurityStamp, không ghi thông tin riêng tư.
    // SecurityStamp là chuỗi ngẫu nhiên của Identity, tự đổi khi mật khẩu đổi. Biết nó cũng không đăng nhập được.
    private string CreateToken(AppUser user, List<string> roles, DateTime expiresAt)
    {
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = TokenIssuer,
            Audience = TokenIssuer,
            Expires = expiresAt,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["role"] = roles,
                [StampClaim] = user.SecurityStamp!
            },
            SigningCredentials = new SigningCredentials(
                GetSigningKey(_configuration), SecurityAlgorithms.HmacSha256)
        });
    }
}
