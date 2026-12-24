using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Phân loại của sản phẩm (ví dụ 100g, 500g), mỗi loại có giá và tồn kho riêng.
// Index hai cột: tên không trùng trong cùng một sản phẩm, nhưng sản phẩm khác vẫn dùng lại được.
[Index(nameof(ProductId), nameof(Name), IsUnique = true)]
public class ProductVariant
{
    public int Id { get; set; }

    // Khóa ngoại: giá trị thật được lưu trong bảng ProductVariants.
    public int ProductId { get; set; }

    // Để đi từ phân loại sang sản phẩm trong code, không tạo thêm cột.
    public Product Product { get; set; } = null!;

    [MaxLength(100)]
    public required string Name { get; set; }

    // Tiền VND không có số lẻ nên phần thập phân là 0.
    [Precision(18, 0)]
    public required decimal Price { get; set; }

    public required int StockQuantity { get; set; }

    // Ẩn riêng phân loại này, các phân loại khác vẫn bán bình thường.
    public bool IsHidden { get; set; }

    // SQL Server tự đổi giá trị này mỗi khi dòng bị sửa,
    // nhờ đó phát hiện hai người cùng sửa và không ghi đè nhầm tồn kho.
    [Timestamp]
    public byte[] RowVersion { get; set; } = null!;
}
