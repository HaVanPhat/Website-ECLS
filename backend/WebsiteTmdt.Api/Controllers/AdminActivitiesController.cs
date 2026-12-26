using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Lịch sử hoạt động, nhân viên và quản trị viên xem được. Cố ý không có API sửa hay xóa nhật ký.
[Authorize(Roles = AppRoles.Staff)]
[ApiController]
[Route("api/admin/activities")]
public class AdminActivitiesController : ControllerBase
{
    private readonly ActivityService _activityService;

    public AdminActivitiesController(ActivityService activityService)
    {
        _activityService = activityService;
    }

    // Ví dụ /api/admin/activities?from=2026-12-01&to=2026-12-31&role=Staff&action=ProductUpdated&search=lan
    [HttpGet]
    public async Task<ActionResult<PagedResult<ActivityDto>>> GetList([FromQuery] ActivityQuery query)
    {
        return await _activityService.GetListAsync(query);
    }
}
