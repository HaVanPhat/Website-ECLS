using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly IConfiguration _configuration;

    public AuthController(AuthService authService, IConfiguration configuration)
    {
        _authService = authService;
        _configuration = configuration;
    }

    // Chỉ tạo tài khoản khách. Tài khoản nhân viên do quản trị viên tạo.
    [HttpPost("register")]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request)
    {
        var user = await _authService.RegisterCustomerAsync(request);
        if (user == null)
        {
            return Problem(detail: "Email này đã được đăng ký.", statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created, user);
    }

    // Khách, nhân viên và quản trị viên dùng chung.
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
        if (response == null)
        {
            return Problem(
                detail: "Email hoặc mật khẩu không đúng, hoặc tài khoản đang bị khóa.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return response;
    }

    // Client ID là mã công khai, nên ai cũng xem được. Để ở backend cho chỉ phải cài một chỗ.
    [HttpGet("google")]
    public ActionResult<GoogleSettingsDto> GetGoogleSettings()
    {
        var clientId = _configuration["Google:ClientId"];
        return new GoogleSettingsDto { ClientId = string.IsNullOrWhiteSpace(clientId) ? null : clientId };
    }

    // Chỉ dành cho khách. Chưa có tài khoản thì tự tạo.
    [HttpPost("google")]
    public async Task<ActionResult<LoginResponse>> LoginWithGoogle(GoogleLoginRequest request)
    {
        var (status, response) = await _authService.LoginWithGoogleAsync(request);
        return status switch
        {
            GoogleLoginStatus.Success => response!,
            // Frontend thấy mã 409 thì hiện ô nhập mật khẩu.
            GoogleLoginStatus.PasswordRequired => Problem(
                detail: "Email này đã có tài khoản. Nhập mật khẩu của tài khoản đó để liên kết với Google.",
                statusCode: StatusCodes.Status409Conflict),
            GoogleLoginStatus.WrongPasswordOrLocked => Problem(
                detail: "Mật khẩu không đúng, hoặc tài khoản đang bị khóa.",
                statusCode: StatusCodes.Status401Unauthorized),
            GoogleLoginStatus.StaffNotAllowed => Problem(
                detail: "Tài khoản nhân viên và quản trị viên phải đăng nhập bằng email và mật khẩu.",
                statusCode: StatusCodes.Status401Unauthorized),
            _ => Problem(
                detail: "Không xác nhận được tài khoản Google. Vui lòng thử lại.",
                statusCode: StatusCodes.Status401Unauthorized)
        };
    }
}
