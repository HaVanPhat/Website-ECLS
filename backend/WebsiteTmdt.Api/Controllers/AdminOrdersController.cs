using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API đơn hàng cho nhân viên. Quản trị viên cũng có vai trò Staff nên dùng được.
[Authorize(Roles = AppRoles.Staff)]
[ApiController]
[Route("api/admin/orders")]
public class AdminOrdersController : ControllerBase
{
    private const string OrderNotFoundMessage = "Không tìm thấy đơn hàng.";

    private readonly OrderManagementService _orderManagementService;

    public AdminOrdersController(OrderManagementService orderManagementService)
    {
        _orderManagementService = orderManagementService;
    }

    // Người đang đăng nhập, để ghi vào lịch sử là ai đã đổi trạng thái.
    private int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<ActionResult<PagedResult<ManageOrderListItemDto>>> GetList([FromQuery] ManageOrderQuery query)
    {
        return await _orderManagementService.GetListAsync(query);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ManageOrderDetailDto>> GetById(int id)
    {
        var order = await _orderManagementService.GetByIdAsync(id);
        if (order == null)
        {
            return Problem(detail: OrderNotFoundMessage, statusCode: StatusCodes.Status404NotFound);
        }

        return order;
    }

    [HttpPut("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        var result = await _orderManagementService.UpdateStatusAsync(id, request.Status!.Value, CurrentUserId);
        return ToResponse(result, "Không thể chuyển đơn sang trạng thái này. Hãy tải lại trang để xem trạng thái hiện tại.");
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(int id, StaffCancelOrderRequest request)
    {
        var result = await _orderManagementService.CancelAsync(id, request.Reason, CurrentUserId);
        return ToResponse(result, "Đơn đã hoàn thành hoặc đã hủy nên không thể hủy.");
    }

    private IActionResult ToResponse(OrderChangeResult result, string notAllowedMessage)
    {
        return result switch
        {
            OrderChangeResult.Success => NoContent(),
            OrderChangeResult.OrderNotFound => Problem(
                detail: OrderNotFoundMessage, statusCode: StatusCodes.Status404NotFound),
            OrderChangeResult.NotAllowed => Problem(
                detail: notAllowedMessage, statusCode: StatusCodes.Status409Conflict),
            OrderChangeResult.StaleData => Problem(
                detail: "Đơn vừa được người khác thay đổi. Hãy tải lại trang.",
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
