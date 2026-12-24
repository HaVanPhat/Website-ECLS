using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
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
}
