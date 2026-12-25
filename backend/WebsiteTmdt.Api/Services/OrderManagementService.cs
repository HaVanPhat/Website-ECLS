using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Logic đơn hàng cho nhân viên: thấy đơn của mọi khách, chuyển trạng thái và hủy.
// Phần hủy và ghi lịch sử dùng lại của OrderService để chỉ có một cách làm.
public class OrderManagementService
{
    // Giống ProductService: tìm không phân biệt hoa thường và dấu.
    private const string SearchCollation = "Latin1_General_100_CI_AI";

    private readonly AppDbContext _db;
    private readonly OrderService _orderService;

    public OrderManagementService(AppDbContext db, OrderService orderService)
    {
        _db = db;
        _orderService = orderService;
    }

    public async Task<PagedResult<ManageOrderListItemDto>> GetListAsync(ManageOrderQuery query)
    {
        var orders = _db.Orders.AsQueryable();

        if (query.Status != null)
        {
            orders = orders.Where(o => o.Status == query.Status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var keyword = query.Search.Trim();
            // Từ khóa không phải số thì orderId là null và không khớp mã đơn nào.
            int? orderId = int.TryParse(keyword, out var number) ? number : null;
            orders = orders.Where(o =>
                o.Id == orderId
                || o.ReceiverPhone.Contains(keyword)
                || EF.Functions.Collate(o.ReceiverName, SearchCollation).Contains(keyword));
        }

        var totalItems = await orders.CountAsync();

        var items = await orders
            .OrderByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new ManageOrderListItemDto
            {
                Id = o.Id,
                Status = o.Status,
                ReceiverName = o.ReceiverName,
                ReceiverPhone = o.ReceiverPhone,
                TotalAmount = o.TotalAmount,
                CreatedAt = o.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<ManageOrderListItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    // Trả null khi không tìm thấy.
    public async Task<ManageOrderDetailDto?> GetByIdAsync(int id)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            return null;
        }

        return new ManageOrderDetailDto
        {
            Id = order.Id,
            Status = order.Status,
            CustomerName = order.Customer.FullName,
            CustomerEmail = order.Customer.Email,
            ReceiverName = order.ReceiverName,
            ReceiverPhone = order.ReceiverPhone,
            ReceiverAddress = order.ReceiverAddress,
            AddressDetail = order.AddressDetail,
            Latitude = order.Latitude,
            Longitude = order.Longitude,
            Note = order.Note,
            Subtotal = order.Subtotal,
            ShippingFee = order.ShippingFee,
            TotalAmount = order.TotalAmount,
            CancelReason = order.CancelReason,
            CreatedAt = order.CreatedAt,
            CompletedAt = order.CompletedAt,
            NextStatus = GetNextStatus(order.Status),
            CanCancel = CanStaffCancel(order.Status),
            Items = await _orderService.GetItemsAsync(order.Id),
            StatusHistories = await _db.OrderStatusHistories
                .Where(h => h.OrderId == order.Id)
                .OrderBy(h => h.Id)
                .Select(h => new OrderStatusHistoryDto
                {
                    FromStatus = h.FromStatus,
                    ToStatus = h.ToStatus,
                    ChangedByName = h.ChangedBy.FullName,
                    ChangedAt = h.ChangedAt
                })
                .ToListAsync()
        };
    }

    public async Task<OrderChangeResult> UpdateStatusAsync(int id, OrderStatus newStatus, int staffId)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null)
        {
            return OrderChangeResult.OrderNotFound;
        }

        if (newStatus != GetNextStatus(order.Status))
        {
            return OrderChangeResult.NotAllowed;
        }

        if (newStatus == OrderStatus.Completed)
        {
            order.CompletedAt = DateTime.UtcNow;
        }

        return await _orderService.ChangeStatusAsync(order, newStatus, staffId);
    }

    public async Task<OrderChangeResult> CancelAsync(int id, string reason, int staffId)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null)
        {
            return OrderChangeResult.OrderNotFound;
        }

        if (!CanStaffCancel(order.Status))
        {
            return OrderChangeResult.NotAllowed;
        }

        return await _orderService.CancelAndRestoreStockAsync(order, staffId, reason);
    }

    // Đơn chỉ đi từng bước theo thứ tự này. Hủy không nằm ở đây vì cần lý do và phải cộng lại kho.
    private static OrderStatus? GetNextStatus(OrderStatus status)
    {
        return status switch
        {
            OrderStatus.Pending => OrderStatus.Confirmed,
            OrderStatus.Confirmed => OrderStatus.Shipping,
            OrderStatus.Shipping => OrderStatus.Completed,
            _ => null
        };
    }

    // Nhân viên hủy được cả khi đang giao, ví dụ khách không nhận hàng.
    private static bool CanStaffCancel(OrderStatus status)
    {
        return status is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Shipping;
    }
}
