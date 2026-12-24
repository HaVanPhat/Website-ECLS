using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Một dòng hàng trong đơn. Mỗi phân loại chỉ có một dòng trong mỗi đơn, mua thêm thì tăng số lượng.
[Index(nameof(OrderId), nameof(ProductVariantId), IsUnique = true)]
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductVariantId { get; set; }
    public ProductVariant ProductVariant { get; set; } = null!;

    // Giá lúc mua, lưu lại vì giá của phân loại có thể đổi sau này.
    [Precision(18, 0)]
    public required decimal UnitPrice { get; set; }

    public required int Quantity { get; set; }
}
