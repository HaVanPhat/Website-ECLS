using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Quản lý tài khoản nhân viên, chỉ quản trị viên dùng được.
[Authorize(Roles = AppRoles.Admin)]
[ApiController]
[Route("api/admin/staff")]
public class AdminStaffController : ControllerBase
{
    private readonly StaffAccountService _staffAccountService;

    public AdminStaffController(StaffAccountService staffAccountService)
    {
        _staffAccountService = staffAccountService;
    }

    [HttpGet]
    public async Task<ActionResult<List<StaffAccountDto>>> GetList()
    {
        return await _staffAccountService.GetListAsync();
    }

    [HttpPost]
    [ProducesResponseType<StaffAccountDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StaffAccountDto>> Create(CreateStaffRequest request)
    {
        var staff = await _staffAccountService.CreateAsync(request);
        if (staff == null)
        {
            return Problem(detail: "Email này đã có tài khoản.", statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created, staff);
    }

    // Khóa vô thời hạn, tới khi quản trị viên mở khóa.
    [HttpPost("{id:int}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Lock(int id)
    {
        return ToResponse(await _staffAccountService.SetLockedAsync(id, true));
    }

    [HttpPost("{id:int}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unlock(int id)
    {
        return ToResponse(await _staffAccountService.SetLockedAsync(id, false));
    }

    private IActionResult ToResponse(ServiceResult result)
    {
        return result switch
        {
            ServiceResult.Success => NoContent(),
            ServiceResult.NotFound => Problem(
                detail: "Không tìm thấy nhân viên.", statusCode: StatusCodes.Status404NotFound),
            ServiceResult.Conflict => Problem(
                detail: "Không khóa được tài khoản quản trị viên.", statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
