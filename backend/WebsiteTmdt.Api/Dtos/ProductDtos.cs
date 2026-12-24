using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Điều kiện xem danh sách, lấy từ phần sau dấu ? trên địa chỉ.
// Ví dụ: /api/products?categoryId=1&search=chè&page=2
public class ProductQuery
{
    // Để trống là xem mọi danh mục.
    public int? CategoryId { get; set; }

    [MaxLength(200, ErrorMessage = "Từ khóa tối đa 200 ký tự.")]
    public string? Search { get; set; }

    [Range(1, 10_000, ErrorMessage = "Số trang phải từ 1 đến 10000.")]
    public int Page { get; set; } = 1;

    // Giới hạn để không ai yêu cầu tải cả bảng trong một lần.
    [Range(1, 50, ErrorMessage = "Mỗi trang chỉ được từ 1 đến 50 sản phẩm.")]
    public int PageSize { get; set; } = 12;
}

// Thông tin gọn cho một ô sản phẩm trong trang danh sách.
public class ProductListItemDto
{
    public required int Id { get; set; }
    public required string Name { get; set; }
    public required string ProducerName { get; set; }
    public required string Unit { get; set; }
    public required string? ImageUrl { get; set; }

    // Giá thấp nhất và cao nhất trong các phân loại, để hiện kiểu "50.000 đ - 220.000 đ".
    public required decimal MinPrice { get; set; }
    public required decimal MaxPrice { get; set; }

    // Còn hàng khi ít nhất một phân loại còn hàng.
    public required bool InStock { get; set; }
}

// Thông tin đầy đủ cho trang chi tiết.
public class ProductDetailDto
{
    public required int Id { get; set; }
    public required int CategoryId { get; set; }
    public required string CategoryName { get; set; }
    public required string Name { get; set; }
    public required string? Description { get; set; }
    public required string ProducerName { get; set; }
    public required string Unit { get; set; }
    public required string? ImageUrl { get; set; }
    public required List<ProductVariantDto> Variants { get; set; }
}

// Một phân loại để khách chọn, ví dụ 100g.
public class ProductVariantDto
{
    public required int Id { get; set; }
    public required string Name { get; set; }
    public required decimal Price { get; set; }
    public required int StockQuantity { get; set; }
}
