using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API đơn hàng của khách. Chỉ vai trò Customer gọi được, và chỉ thấy đơn của chính mình.
[Authorize(Roles = AppRoles.Customer)]
[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private const string OrderNotFoundMessage = "Không tìm thấy đơn hàng.";

    private readonly OrderService _orderService;

    public OrdersController(OrderService orderService)
    {
        _orderService = orderService;
    }

    // Lấy Id khách từ vé đăng nhập, không nhận từ frontend, để không ai đặt hay xem đơn thay người khác.
    private int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);

    [HttpPost]
    [ProducesResponseType<OrderDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderDetailDto>> Create(CreateOrderRequest request)
    {
        var (orderId, errors) = await _orderService.CreateAsync(CurrentUserId, request);
        if (orderId == null)
        {
            return Problem(detail: string.Join(" ", errors), statusCode: StatusCodes.Status409Conflict);
        }

        var order = await _orderService.GetByIdAsync(CurrentUserId, orderId.Value);
        return CreatedAtAction(nameof(GetById), new { id = orderId }, order);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetList([FromQuery] OrderQuery query)
    {
        return await _orderService.GetListAsync(CurrentUserId, query);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailDto>> GetById(int id)
    {
        var order = await _orderService.GetByIdAsync(CurrentUserId, id);
        if (order == null)
        {
            return Problem(detail: OrderNotFoundMessage, statusCode: StatusCodes.Status404NotFound);
        }

        return order;
    }

    // Dùng POST vì đây là đổi trạng thái, đơn vẫn còn trong database chứ không bị xóa.
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(int id, CancelOrderRequest request)
    {
        var result = await _orderService.CancelByCustomerAsync(CurrentUserId, id, request.Reason);
        return result switch
        {
            OrderChangeResult.Success => NoContent(),
            OrderChangeResult.OrderNotFound => Problem(
                detail: OrderNotFoundMessage, statusCode: StatusCodes.Status404NotFound),
            OrderChangeResult.NotAllowed => Problem(
                detail: "Đơn đã giao cho bên vận chuyển hoặc đã kết thúc nên không thể tự hủy.",
                statusCode: StatusCodes.Status409Conflict),
            OrderChangeResult.StaleData => Problem(
                detail: "Đơn vừa được cập nhật. Hãy tải lại trang.", statusCode: StatusCodes.Status409Conflict),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
