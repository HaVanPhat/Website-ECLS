using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API trang cá nhân. Vai trò nào cũng dùng được, và chỉ xem, sửa được tài khoản của chính mình.
[Authorize]
[ApiController]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly ProfileService _profileService;
    private readonly AuthService _authService;

    public ProfileController(ProfileService profileService, AuthService authService)
    {
        _profileService = profileService;
        _authService = authService;
    }

    // Lấy Id từ vé đăng nhập, không nhận từ frontend, để không ai sửa được tài khoản của người khác.
    private int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<ActionResult<ProfileDto>> Get()
    {
        return await _profileService.GetAsync(CurrentUserId);
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(UpdateProfileRequest request)
    {
        await _profileService.UpdateAsync(CurrentUserId, request);
        return NoContent();
    }

    [HttpPut("avatar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateAvatar(IFormFile file)
    {
        return await _profileService.UpdateAvatarAsync(CurrentUserId, file) switch
        {
            AvatarChangeResult.Success => NoContent(),
            AvatarChangeResult.TooLarge => Problem(
                detail: $"Ảnh tối đa {ImageStorage.MaxMegabytes} MB.", statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(
                detail: "Chỉ nhận ảnh JPG, PNG hoặc WebP.", statusCode: StatusCodes.Status400BadRequest)
        };
    }

    [HttpDelete("avatar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveAvatar()
    {
        await _profileService.RemoveAvatarAsync(CurrentUserId);
        return NoContent();
    }

    // Đổi mật khẩu, hoặc đặt lần đầu với tài khoản Google. Trả vé mới, vì mọi vé cũ đều hết dùng được.
    [HttpPut("password")]
    public async Task<ActionResult<LoginResponse>> ChangePassword(ChangePasswordRequest request)
    {
        var (status, response) = await _authService.ChangePasswordAsync(CurrentUserId, request);
        return status switch
        {
            PasswordChangeStatus.Success => response!,
            // Dùng 400 thay vì 401, vì frontend hiểu 401 là vé hết hạn và sẽ tự đăng xuất.
            PasswordChangeStatus.WrongPassword => Problem(
                detail: "Mật khẩu hiện tại không đúng.",
                statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(
                detail: "Bạn đã nhập sai mật khẩu nhiều lần. Vui lòng thử lại sau 5 phút.",
                statusCode: StatusCodes.Status400BadRequest)
        };
    }
}
