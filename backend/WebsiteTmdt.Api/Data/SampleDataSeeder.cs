using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Data;

// Nạp hàng mẫu để có dữ liệu chạy thử. Chỉ gọi ở môi trường Development.
public static class SampleDataSeeder
{
    private const string SampleProducer = "Cơ sở sản xuất mẫu";
    private const string SampleDescription = "Dữ liệu mẫu để chạy thử";

    public static async Task SeedAsync(AppDbContext db)
    {
        // Đã có danh mục thì dừng, để không nạp trùng mỗi lần khởi động
        // và không trộn hàng mẫu vào dữ liệu người dùng tự nhập.
        if (await db.Categories.AnyAsync())
        {
            return;
        }

        db.Categories.AddRange(
            new Category
            {
                Name = "Chè (mẫu)",
                Products =
                [
                    CreateProduct("Chè xanh (mẫu)", "gói",
                        CreateVariant("100g", 50_000, 30),
                        CreateVariant("500g", 220_000, 12)),
                    CreateProduct("Chè đinh (mẫu)", "hộp",
                        CreateVariant("100g", 150_000, 20),
                        CreateVariant("500g", 700_000, 5))
                ]
            },
            new Category
            {
                Name = "Mật ong (mẫu)",
                Products =
                [
                    CreateProduct("Mật ong rừng (mẫu)", "chai",
                        CreateVariant("Mặc định", 150_000, 8)),
                    // Tồn kho 0 để thử giao diện "hết hàng".
                    CreateProduct("Mật ong hoa nhãn (mẫu)", "chai",
                        CreateVariant("Mặc định", 120_000, 0))
                ]
            },
            new Category
            {
                Name = "Nông sản khô (mẫu)",
                Products =
                [
                    CreateProduct("Miến dong (mẫu)", "gói",
                        CreateVariant("Mặc định", 40_000, 50)),
                    CreateProduct("Nấm hương khô (mẫu)", "gói",
                        CreateVariant("100g", 45_000, 25),
                        CreateVariant("500g", 200_000, 10))
                ]
            });

        // Lưu một lần: lỗi giữa chừng thì không dòng nào được ghi.
        await db.SaveChangesAsync();
    }

    private static Product CreateProduct(string name, string unit, params ProductVariant[] variants)
    {
        return new Product
        {
            Name = name,
            Unit = unit,
            ProducerName = SampleProducer,
            Description = SampleDescription,
            Variants = [.. variants]
        };
    }

    private static ProductVariant CreateVariant(string name, decimal price, int stockQuantity)
    {
        return new ProductVariant { Name = name, Price = price, StockQuantity = stockQuantity };
    }
}
