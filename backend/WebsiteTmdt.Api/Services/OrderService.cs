using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Kết quả khi đổi trạng thái hoặc hủy đơn.
public enum OrderChangeResult
{
    Success,
    OrderNotFound,
    NotAllowed,
    StaleData
}

// Logic đơn hàng cho khách: đặt, xem và hủy đơn của chính mình.
public class OrderService
{
    private readonly AppDbContext _db;

    public OrderService(AppDbContext db)
    {
        _db = db;
    }

    // Trả Id của đơn mới. Khi không đặt được thì OrderId là null và Errors nói rõ vướng sản phẩm nào.
    public async Task<(int? OrderId, List<string> Errors)> CreateAsync(int customerId, CreateOrderRequest request)
    {
        // Gộp các dòng trùng phân loại, vì mỗi phân loại chỉ có một dòng trong đơn.
        // Sắp theo Id để hai đơn cùng lúc luôn khóa hàng theo cùng thứ tự, không chờ nhau vòng tròn.
        var lines = request.Items
            .GroupBy(i => i.ProductVariantId!.Value)
            .Select(g => new { VariantId = g.Key, Quantity = g.Sum(i => i.Quantity!.Value) })
            .OrderBy(l => l.VariantId)
            .ToList();

        // Trừ kho và tạo đơn cùng thành công hoặc cùng bị hủy.
        // Thoát hàm mà chưa Commit thì mọi thay đổi tự được hoàn lại.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var missingIds = new List<int>();
        foreach (var line in lines)
        {
            // Kiểm tra và trừ kho trong một câu lệnh SQL. Nếu đọc trước rồi mới trừ,
            // hai khách mua cùng lúc có thể cùng thấy còn 1 gói và cùng mua được.
            var updatedRows = await _db.ProductVariants
                .Where(v => v.Id == line.VariantId
                    && !v.IsHidden
                    && !v.Product.IsHidden
                    && v.StockQuantity >= line.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(
                    v => v.StockQuantity, v => v.StockQuantity - line.Quantity));

            if (updatedRows == 0)
            {
                missingIds.Add(line.VariantId);
            }
        }

        var variantIds = lines.Select(l => l.VariantId).ToList();
        var variants = await _db.ProductVariants
            .Where(v => variantIds.Contains(v.Id))
            .Select(v => new
            {
                v.Id,
                v.Name,
                v.Price,
                v.StockQuantity,
                ProductName = v.Product.Name,
                IsHidden = v.IsHidden || v.Product.IsHidden
            })
            .ToDictionaryAsync(v => v.Id);

        if (missingIds.Count > 0)
        {
            var errors = missingIds.Select(id =>
            {
                if (!variants.TryGetValue(id, out var variant))
                {
                    return $"Không tìm thấy phân loại có mã {id}.";
                }

                var name = $"{variant.ProductName} ({variant.Name})";
                return variant.IsHidden
                    ? $"{name} đã ngừng bán."
                    : $"{name} chỉ còn {variant.StockQuantity}, không đủ số lượng bạn đặt.";
            }).ToList();
            return (null, errors);
        }

        var items = lines.Select(l => new OrderItem
        {
            ProductVariantId = l.VariantId,
            UnitPrice = variants[l.VariantId].Price,
            Quantity = l.Quantity
        }).ToList();
        var subtotal = items.Sum(i => i.UnitPrice * i.Quantity);

        var order = new Order
        {
            CustomerId = customerId,
            ReceiverName = request.ReceiverName.Trim(),
            ReceiverPhone = request.ReceiverPhone,
            ReceiverAddress = request.ReceiverAddress.Trim(),
            AddressDetail = CleanText(request.AddressDetail),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Note = CleanText(request.Note),
            Subtotal = subtotal,
            // Chưa thu phí giao hàng nên ShippingFee là 0 và tổng tiền bằng tiền hàng.
            ShippingFee = 0,
            TotalAmount = subtotal,
            Items = items,
            StatusHistories =
            [
                new OrderStatusHistory { ToStatus = OrderStatus.Pending, ChangedById = customerId }
            ]
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (order.Id, []);
    }

    public async Task<PagedResult<OrderListItemDto>> GetListAsync(int customerId, OrderQuery query)
    {
        var orders = _db.Orders.Where(o => o.CustomerId == customerId);
        var totalItems = await orders.CountAsync();

        var items = await orders
            .OrderByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OrderListItemDto
            {
                Id = o.Id,
                Status = o.Status,
                TotalAmount = o.TotalAmount,
                CreatedAt = o.CreatedAt,
                Items = o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemSummaryDto
                    {
                        ProductName = i.ProductVariant.Product.Name,
                        VariantName = i.ProductVariant.Name,
                        Unit = i.ProductVariant.Product.Unit,
                        Quantity = i.Quantity
                    })
                    .ToList()
            })
            .ToListAsync();

        return new PagedResult<OrderListItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    // Trả null khi không có đơn, hoặc đơn là của người khác. Không phân biệt hai trường hợp
    // để người lạ không dò được mã đơn nào có thật.
    public async Task<OrderDetailDto?> GetByIdAsync(int customerId, int id)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customerId);
        if (order == null)
        {
            return null;
        }

        return new OrderDetailDto
        {
            Id = order.Id,
            Status = order.Status,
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
            CanCancel = CanCustomerCancel(order.Status),
            Items = await GetItemsAsync(order.Id)
        };
    }

    public async Task<OrderChangeResult> CancelByCustomerAsync(int customerId, int id, string? reason)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id && o.CustomerId == customerId);
        if (order == null)
        {
            return OrderChangeResult.OrderNotFound;
        }

        if (!CanCustomerCancel(order.Status))
        {
            return OrderChangeResult.NotAllowed;
        }

        return await CancelAndRestoreStockAsync(order, customerId, reason);
    }

    // Các hàm dưới đây dùng chung với OrderManagementService.

    public async Task<List<OrderItemDto>> GetItemsAsync(int orderId)
    {
        return await _db.OrderItems
            .Where(i => i.OrderId == orderId)
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDto
            {
                ProductId = i.ProductVariant.ProductId,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductVariant.Product.Name,
                VariantName = i.ProductVariant.Name,
                Unit = i.ProductVariant.Product.Unit,
                ImageUrl = i.ProductVariant.Product.ImageUrl,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity
            })
            .ToListAsync();
    }

    // Nơi gọi phải tự kiểm tra quyền hủy trước, vì khách và nhân viên có quy tắc khác nhau.
    public async Task<OrderChangeResult> CancelAndRestoreStockAsync(Order order, int changedById, string? reason)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        order.CancelReason = CleanText(reason);
        // Lưu trạng thái trước khi cộng kho: nếu có người vừa hủy đơn này rồi
        // thì dừng ngay ở đây, kho không bị cộng hai lần.
        var result = await ChangeStatusAsync(order, OrderStatus.Cancelled, changedById);
        if (result != OrderChangeResult.Success)
        {
            return result;
        }

        var items = await _db.OrderItems
            .Where(i => i.OrderId == order.Id)
            .OrderBy(i => i.ProductVariantId)
            .Select(i => new { i.ProductVariantId, i.Quantity })
            .ToListAsync();
        foreach (var item in items)
        {
            await _db.ProductVariants
                .Where(v => v.Id == item.ProductVariantId)
                .ExecuteUpdateAsync(s => s.SetProperty(
                    v => v.StockQuantity, v => v.StockQuantity + item.Quantity));
        }

        await transaction.CommitAsync();
        return OrderChangeResult.Success;
    }

    // Đổi trạng thái và ghi lịch sử trong cùng một lần lưu, nên không bao giờ thiếu lịch sử.
    public async Task<OrderChangeResult> ChangeStatusAsync(Order order, OrderStatus newStatus, int changedById)
    {
        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = order.Status,
            ToStatus = newStatus,
            ChangedById = changedById
        });
        order.Status = newStatus;

        try
        {
            await _db.SaveChangesAsync();
            return OrderChangeResult.Success;
        }
        // RowVersion khác lúc đọc: người khác vừa đổi đơn này.
        catch (DbUpdateConcurrencyException)
        {
            return OrderChangeResult.StaleData;
        }
    }

    // Khách tự hủy được tới trước khi hàng giao cho bên vận chuyển.
    private static bool CanCustomerCancel(OrderStatus status)
    {
        return status is OrderStatus.Pending or OrderStatus.Confirmed;
    }

    // Ô không bắt buộc mà chỉ gõ dấu cách thì coi như bỏ trống.
    internal static string? CleanText(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
