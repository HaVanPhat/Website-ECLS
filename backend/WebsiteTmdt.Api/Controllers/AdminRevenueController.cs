using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Báo cáo doanh thu, chỉ quản trị viên xem được.
[Authorize(Roles = AppRoles.Admin)]
[ApiController]
[Route("api/admin/revenue")]
public class AdminRevenueController : ControllerBase
{
    private readonly RevenueService _revenueService;

    public AdminRevenueController(RevenueService revenueService)
    {
        _revenueService = revenueService;
    }

    // Ví dụ /api/admin/revenue?from=2026-12-01&to=2026-12-31
    [HttpGet]
    public async Task<ActionResult<RevenueReportDto>> GetReport([FromQuery] RevenueQuery query)
    {
        return await _revenueService.GetReportAsync(query.From!.Value, query.To!.Value);
    }
}
