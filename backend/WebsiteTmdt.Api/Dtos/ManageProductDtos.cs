using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Một dòng trong bảng sản phẩm của trang quản trị. Khác bản cho khách ở chỗ có cả hàng đã ẩn.
public class ManageProductListItemDto
{
    public required int Id { get; set; }
    public required string Name { get; set; }
    public required string CategoryName { get; set; }
    public required string Unit { get; set; }
    public required string? ImageUrl { get; set; }
    public required bool IsHidden { get; set; }

    // Tính trên mọi phân loại, kể cả phân loại đang ẩn.
    public required int VariantCount { get; set; }
    public required decimal MinPrice { get; set; }
    public required decimal MaxPrice { get; set; }
    public required int TotalStock { get; set; }
}

// Thông tin đầy đủ để đổ vào form sửa sản phẩm.
public class ManageProductDetailDto
{
    public required int Id { get; set; }
    public required int CategoryId { get; set; }
    public required string CategoryName { get; set; }
    public required string Name { get; set; }
    public required string? Description { get; set; }
    public required string ProducerName { get; set; }
    public required string Unit { get; set; }
    public required string? ImageUrl { get; set; }
    public required bool IsHidden { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required List<ManageProductVariantDto> Variants { get; set; }
}

public class ManageProductVariantDto
{
    public required int Id { get; set; }
    public required string Name { get; set; }
    public required decimal Price { get; set; }
    public required int StockQuantity { get; set; }
    public required bool IsHidden { get; set; }

    // Frontend giữ lại và gửi kèm khi lưu, để biết dữ liệu có vừa bị người khác đổi không.
    public required byte[] RowVersion { get; set; }
}

// Các ô chung của form thêm và form sửa. Hai form bên dưới kế thừa để không viết lại quy tắc.
public abstract class SaveProductRequest
{
    // Có dấu ? để phân biệt "chưa chọn" với số 0.
    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [MaxLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự.")]
    public string Name { get; set; } = "";

    [MaxLength(5000, ErrorMessage = "Mô tả tối đa 5000 ký tự.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập cơ sở sản xuất.")]
    [MaxLength(200, ErrorMessage = "Cơ sở sản xuất tối đa 200 ký tự.")]
    public string ProducerName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính.")]
    [MaxLength(20, ErrorMessage = "Đơn vị tính tối đa 20 ký tự.")]
    public string Unit { get; set; } = "";
}

public class CreateProductRequest : SaveProductRequest, IValidatableObject
{
    // Giá và tồn kho nằm ở phân loại, nên sản phẩm nào cũng phải có ít nhất một.
    [Required(ErrorMessage = "Vui lòng nhập ít nhất một phân loại.")]
    [MinLength(1, ErrorMessage = "Vui lòng nhập ít nhất một phân loại.")]
    [MaxLength(50, ErrorMessage = "Mỗi sản phẩm tối đa 50 phân loại.")]
    public List<SaveVariantRequest> Variants { get; set; } = [];

    // Quy tắc mà các dòng [Required], [MaxLength]... không diễn tả được:
    // danh sách có phần tử nhưng phần tử đó là null. ASP.NET Core tự gọi hàm này.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Variants.Any(v => v == null))
        {
            yield return new ValidationResult("Phân loại không được để trống.", [nameof(Variants)]);
        }
    }
}

public class UpdateProductRequest : SaveProductRequest
{
    // Có dấu ? để thiếu ô này thì báo lỗi, thay vì ngầm hiểu là "không ẩn" và làm hàng đang ẩn hiện lại.
    [Required(ErrorMessage = "Vui lòng chọn ẩn hoặc hiện.")]
    public bool? IsHidden { get; set; }
}

public class SaveVariantRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên phân loại.")]
    [MaxLength(100, ErrorMessage = "Tên phân loại tối đa 100 ký tự.")]
    public string Name { get; set; } = "";

    // Chặn số lẻ, vì database lưu giá không có phần thập phân và sẽ tự làm tròn mà không báo.
    [Required(ErrorMessage = "Vui lòng nhập giá.")]
    [RegularExpression(@"^\d+$", ErrorMessage = "Giá phải là số nguyên, không âm.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giá phải từ 0 đến 1 tỷ đồng.")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tồn kho.")]
    [Range(0, 1_000_000, ErrorMessage = "Tồn kho phải từ 0 đến 1.000.000.")]
    public int? StockQuantity { get; set; }
}

public class UpdateVariantRequest : SaveVariantRequest
{
    [Required(ErrorMessage = "Vui lòng chọn ẩn hoặc hiện.")]
    public bool? IsHidden { get; set; }

    // Gửi lại đúng giá trị đã nhận khi mở form, để phát hiện dữ liệu đã bị đổi trong lúc đó.
    [Required(ErrorMessage = "Thiếu RowVersion của phân loại.")]
    public byte[]? RowVersion { get; set; }
}
