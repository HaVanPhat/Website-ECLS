using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Dữ liệu API trả về. Không trả thẳng entity để không lộ cột thừa.
public class CategoryDto
{
    public required int Id { get; set; }
    public required string Name { get; set; }
}

// Dữ liệu frontend gửi lên khi thêm hoặc sửa. Sai quy tắc bên dưới thì tự động trả lỗi 400.
public class SaveCategoryRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
    [MaxLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
    public string Name { get; set; } = "";
}
