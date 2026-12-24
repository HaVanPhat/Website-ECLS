using System.Text;
using Microsoft.AspNetCore.Identity;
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

    private const int TokenHours = 8;

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext db, UserManager<AppUser> userManager, IConfiguration configuration)
    {
        _db = db;
        _userManager = userManager;
        _configuration = configuration;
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
        if (user == null || await _userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            // Đếm số lần sai, đủ số lần cài trong Program.cs thì Identity tự khóa tạm.
            await _userManager.AccessFailedAsync(user);
            return null;
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var expiresAt = DateTime.UtcNow.AddHours(TokenHours);
        return new LoginResponse
        {
            Token = CreateToken(user, roles, expiresAt),
            ExpiresAt = expiresAt,
            User = new UserDto { Id = user.Id, FullName = user.FullName, Email = user.Email!, Roles = roles }
        };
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
    // Vì vậy chỉ ghi Id và vai trò, không ghi thông tin riêng tư.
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
                ["role"] = roles
            },
            SigningCredentials = new SigningCredentials(
                GetSigningKey(_configuration), SecurityAlgorithms.HmacSha256)
        });
    }
}
