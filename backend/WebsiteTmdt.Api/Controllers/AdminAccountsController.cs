using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Tài khoản khách và nhân viên. Nhân viên chỉ xem được danh sách và trang cá nhân.
// Mỗi API làm thay đổi tài khoản có thêm Authorize riêng, đòi vai trò Admin.
[Authorize(Roles = AppRoles.Staff)]
[ApiController]
[Route("api/admin/accounts")]
public class AdminAccountsController : ControllerBase
{
    private readonly AccountManagementService _accountManagementService;

    public AdminAccountsController(AccountManagementService accountManagementService)
    {
        _accountManagementService = accountManagementService;
    }

    // Ví dụ /api/admin/accounts?role=Customer&status=Locked&search=lan
    [HttpGet]
    public async Task<ActionResult<PagedResult<AccountDto>>> GetList([FromQuery] AccountQuery query)
    {
        return await _accountManagementService.GetListAsync(query);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountDetailDto>> GetDetail(int id)
    {
        var account = await _accountManagementService.GetDetailAsync(id);
        return account == null
            ? Problem(detail: "Không tìm thấy tài khoản.", statusCode: StatusCodes.Status404NotFound)
            : account;
    }

    // Tạo tài khoản nhân viên. Khách thì tự đăng ký.
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ProducesResponseType<AccountDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountDto>> CreateStaff(CreateStaffAccountRequest request)
    {
        var staff = await _accountManagementService.CreateStaffAsync(request);
        if (staff == null)
        {
            return Problem(
                detail: "Email này đã có tài khoản. Nếu là khách hàng, hãy tìm trong danh sách rồi bấm Đưa lên nhân viên.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created, staff);
    }

    // Khóa vô thời hạn, tới khi quản trị viên mở khóa.
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Lock(int id)
    {
        return ToResponse(await _accountManagementService.SetLockedAsync(id, true));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unlock(int id)
    {
        return ToResponse(await _accountManagementService.SetLockedAsync(id, false));
    }

    // Đưa một tài khoản khách lên nhân viên.
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/promote")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Promote(int id, PromoteAccountRequest request)
    {
        return ToResponse(await _accountManagementService.PromoteAsync(id, request.Password));
    }

    // Gỡ quyền nhân viên, tài khoản trở lại là khách.
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/demote")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Demote(int id)
    {
        return ToResponse(await _accountManagementService.DemoteAsync(id));
    }

    private IActionResult ToResponse(AccountChangeResult result)
    {
        return result switch
        {
            AccountChangeResult.Success => NoContent(),
            AccountChangeResult.NotFound => Problem(
                detail: "Không tìm thấy tài khoản, hoặc vai trò của tài khoản vừa thay đổi. Hãy tải lại trang.",
                statusCode: StatusCodes.Status404NotFound),
            AccountChangeResult.AdminNotAllowed => Problem(
                detail: "Không khóa hay gỡ quyền được tài khoản quản trị viên.",
                statusCode: StatusCodes.Status409Conflict),
            AccountChangeResult.PasswordRequired => Problem(
                detail: "Tài khoản này tạo bằng Google nên chưa có mật khẩu. Hãy đặt mật khẩu ban đầu.",
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
