using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Models;

// Thông tin chung của sản phẩm. Giá và tồn kho nằm ở từng phân loại, không nằm ở đây.
public class Product
{
    public int Id { get; set; }

    // Khóa ngoại: giá trị thật được lưu trong bảng Products.
    public int CategoryId { get; set; }

    // Để đi từ sản phẩm sang danh mục trong code, không tạo thêm cột.
    // "= null!" vì EF Core sẽ gán giá trị khi mình yêu cầu tải kèm danh mục.
    public Category Category { get; set; } = null!;

    [MaxLength(200)]
    public required string Name { get; set; }

    // Dấu ? nghĩa là được để trống.
    public string? Description { get; set; }

    [MaxLength(200)]
    public required string ProducerName { get; set; }

    // Đơn vị tính (gói, hộp, chai) để hiện giá kiểu "100.000 đ / gói".
    [MaxLength(20)]
    public required string Unit { get; set; }

    // Chỉ lưu đường dẫn, file ảnh không nằm trong database.
    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    // Ẩn thay vì xóa, vì sản phẩm có thể đã nằm trong đơn hàng cũ.
    public bool IsHidden { get; set; }

    // Lưu giờ UTC để không phụ thuộc múi giờ của máy chủ.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Một sản phẩm có nhiều phân loại (quan hệ 1-n).
    public List<ProductVariant> Variants { get; set; } = [];
}
