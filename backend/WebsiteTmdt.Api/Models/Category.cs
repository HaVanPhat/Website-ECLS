using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace WebsiteTmdt.Api.Models;

// Chặn trùng tên ngay ở database, phòng khi hai người cùng thêm một lúc.
[Index(nameof(Name), IsUnique = true)]
public class Category
{
    public int Id { get; set; }

    [MaxLength(100)]
    public required string Name { get; set; }

    // Một danh mục có nhiều sản phẩm (quan hệ 1-n).
    public List<Product> Products { get; set; } = [];
}
