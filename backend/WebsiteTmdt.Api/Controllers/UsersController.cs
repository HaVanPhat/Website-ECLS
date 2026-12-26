using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Trang cá nhân của khách, cho người khác xem. Phải đăng nhập mới xem được.
[Authorize]
[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly ProfileService _profileService;

    public UsersController(ProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PublicProfileDto>> Get(int id)
    {
        var profile = await _profileService.GetPublicAsync(id);
        // Bị khóa hay không tồn tại đều báo giống nhau, để không lộ ai đang bị khóa.
        return profile == null
            ? Problem(detail: "Không tìm thấy trang cá nhân này.", statusCode: StatusCodes.Status404NotFound)
            : profile;
    }
}
