using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Công việc nội bộ. Nhân viên xem mọi việc và file kèm theo, đánh dấu đã xem và gửi kiểm tra việc của mình.
// Tạo, sửa, duyệt và trả lại có thêm Authorize riêng, đòi vai trò Admin.
[Authorize(Roles = AppRoles.Staff)]
[ApiController]
[Route("api/admin/tasks")]
public class AdminTasksController : ControllerBase
{
    private readonly WorkTaskService _workTaskService;

    public AdminTasksController(WorkTaskService workTaskService)
    {
        _workTaskService = workTaskService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);

    // Ví dụ /api/admin/tasks?assigneeId=3&state=Overdue
    [HttpGet]
    public async Task<ActionResult<PagedResult<WorkTaskDto>>> GetList([FromQuery] WorkTaskQuery query)
    {
        return await _workTaskService.GetListAsync(query, CurrentUserId, User.IsInRole(AppRoles.Admin));
    }

    // Số việc chưa xem của người đang đăng nhập.
    [HttpGet("unseen-count")]
    public async Task<ActionResult<int>> GetUnseenCount()
    {
        return await _workTaskService.CountUnseenAsync(CurrentUserId);
    }

    // Những người giao việc được, dùng cho ô chọn người làm.
    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("assignees")]
    public async Task<ActionResult<List<AssigneeDto>>> GetAssignees()
    {
        return await _workTaskService.GetAssigneesAsync();
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Create([FromForm] SaveWorkTaskRequest request)
    {
        return ToResponse(await _workTaskService.CreateAsync(request, CurrentUserId));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, [FromForm] SaveWorkTaskRequest request)
    {
        return ToResponse(await _workTaskService.UpdateAsync(id, request));
    }

    // Tải file giao việc hoặc file báo cáo. Mọi nhân viên tải được, khách thì không.
    [HttpGet("{id:int}/attachment")]
    public async Task<IActionResult> GetAttachment(int id)
    {
        return ToFileResponse(await _workTaskService.OpenFileAsync(id, isReport: false));
    }

    [HttpGet("{id:int}/report")]
    public async Task<IActionResult> GetReport(int id)
    {
        return ToFileResponse(await _workTaskService.OpenFileAsync(id, isReport: true));
    }

    [HttpPost("{id:int}/seen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkSeen(int id)
    {
        return ToResponse(await _workTaskService.SetSeenAsync(id, CurrentUserId, isSeen: true));
    }

    [HttpPost("{id:int}/unseen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkUnseen(int id)
    {
        return ToResponse(await _workTaskService.SetSeenAsync(id, CurrentUserId, isSeen: false));
    }

    // Người làm báo đã làm xong và chờ duyệt, có thể kèm file báo cáo.
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(int id, [FromForm] SubmitWorkTaskRequest request)
    {
        return ToResponse(await _workTaskService.SubmitAsync(id, CurrentUserId, request.Report));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Approve(int id)
    {
        return ToResponse(await _workTaskService.ApproveAsync(id));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost("{id:int}/return")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Return(int id, ReturnWorkTaskRequest request)
    {
        return ToResponse(await _workTaskService.ReturnAsync(id, request.Reason));
    }

    private IActionResult ToFileResponse((Stream Content, string Name)? file)
    {
        // Có tên file thì trình duyệt luôn tải về, không mở ngay trong trang web.
        return file == null
            ? Problem(detail: "Không tìm thấy file này.", statusCode: StatusCodes.Status404NotFound)
            : File(file.Value.Content, "application/octet-stream", file.Value.Name);
    }

    private IActionResult ToResponse(WorkTaskResult result)
    {
        return result switch
        {
            WorkTaskResult.Success => NoContent(),
            WorkTaskResult.NotFound => Problem(
                detail: "Không tìm thấy công việc này, hoặc việc này không được giao cho bạn.",
                statusCode: StatusCodes.Status404NotFound),
            WorkTaskResult.WrongStatus => Problem(
                detail: "Trạng thái công việc vừa thay đổi nên không làm được thao tác này. Hãy xem lại trạng thái mới.",
                statusCode: StatusCodes.Status409Conflict),
            WorkTaskResult.InvalidAssignee => Problem(
                detail: "Chỉ giao việc được cho nhân viên hoặc quản trị viên không bị khóa. Hãy chọn người khác.",
                statusCode: StatusCodes.Status400BadRequest),
            WorkTaskResult.DueDateInPast => Problem(
                detail: "Hạn không được ở trong quá khứ.",
                statusCode: StatusCodes.Status400BadRequest),
            WorkTaskResult.FileTooLarge => Problem(
                detail: $"File tối đa {TaskFileStorage.MaxMegabytes} MB.",
                statusCode: StatusCodes.Status400BadRequest),
            WorkTaskResult.InvalidFile => Problem(
                detail: "Chỉ nhận file PDF, Word (.docx) hoặc Excel (.xlsx).",
                statusCode: StatusCodes.Status400BadRequest),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
