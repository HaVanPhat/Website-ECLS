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
            return Problem(
                detail: "Email này đã có tài khoản. Nếu là khách hàng, hãy dùng nút Đưa khách lên nhân viên.",
                statusCode: StatusCodes.Status409Conflict);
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

    // Ví dụ /api/admin/staff/candidates?search=lan
    [HttpGet("candidates")]
    public async Task<ActionResult<List<StaffCandidateDto>>> FindCandidates([FromQuery] StaffCandidateQuery query)
    {
        return await _staffAccountService.FindCandidatesAsync(query.Search);
    }

    // Đưa một tài khoản khách lên nhân viên.
    [HttpPost("{id:int}/promote")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Promote(int id, PromoteStaffRequest request)
    {
        return ToResponse(await _staffAccountService.PromoteAsync(id, request.Password));
    }

    // Gỡ quyền nhân viên, tài khoản trở lại là khách.
    [HttpPost("{id:int}/demote")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Demote(int id)
    {
        return ToResponse(await _staffAccountService.DemoteAsync(id));
    }

    private IActionResult ToResponse(StaffChangeResult result)
    {
        return result switch
        {
            StaffChangeResult.Success => NoContent(),
            StaffChangeResult.NotFound => Problem(
                detail: "Không tìm thấy tài khoản, hoặc vai trò của tài khoản vừa thay đổi. Hãy tải lại trang.",
                statusCode: StatusCodes.Status404NotFound),
            StaffChangeResult.AdminNotAllowed => Problem(
                detail: "Không khóa hay gỡ quyền được tài khoản quản trị viên.",
                statusCode: StatusCodes.Status409Conflict),
            StaffChangeResult.PasswordRequired => Problem(
                detail: "Tài khoản này tạo bằng Google nên chưa có mật khẩu. Hãy đặt mật khẩu ban đầu.",
                statusCode: StatusCodes.Status409Conflict),
            StaffChangeResult.MustUnlockFirst => Problem(
                detail: "Tài khoản đang bị khóa. Hãy mở khóa trước khi gỡ quyền.",
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
