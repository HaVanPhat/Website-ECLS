using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Database riêng cho test: xóa và tạo lại mỗi lần chạy, xong thì xóa. Không đụng tới WebsiteTmdtDb.
// Dùng SQL Server thật vì transaction, RowVersion và trừ kho cùng lúc không thử được bằng database giả.
public class TestDatabase : IAsyncLifetime
{
    // Biến môi trường để sau này GitHub Actions dùng được SQL Server khác mà không phải sửa code.
    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Server=localhost;Database=WebsiteTmdtTestDb;Trusted_Connection=True;TrustServerCertificate=True";

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        // Tạo bảng bằng migration, nên test luôn chạy trên đúng cấu trúc của database thật.
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    // Mỗi DbContext ứng với một request. Muốn giả lập hai người dùng cùng lúc thì tạo hai cái.
    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
        return new AppDbContext(options);
    }

    // Mỗi test tự tạo dữ liệu riêng, nên test này không làm sai kết quả test khác.
    public async Task<int> AddUserAsync()
    {
        await using var db = CreateContext();
        var email = $"{Guid.NewGuid():N}@example.com";
        var user = new AppUser { FullName = "Người dùng test", Email = email, UserName = email };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    // Tạo một sản phẩm có đúng một phân loại, trả về Id của phân loại.
    public async Task<int> AddVariantAsync(
        decimal price = 50_000, int stock = 10, bool variantHidden = false, bool productHidden = false)
    {
        await using var db = CreateContext();
        var variant = new ProductVariant
        {
            Name = "100g",
            Price = price,
            StockQuantity = stock,
            IsHidden = variantHidden,
            Product = new Product
            {
                Name = "Chè test",
                ProducerName = "Cơ sở test",
                Unit = "gói",
                IsHidden = productHidden,
                Category = new Category { Name = Guid.NewGuid().ToString() }
            }
        };
        db.ProductVariants.Add(variant);
        await db.SaveChangesAsync();
        return variant.Id;
    }

    public async Task<int> GetStockAsync(int variantId)
    {
        await using var db = CreateContext();
        return await db.ProductVariants
            .Where(v => v.Id == variantId)
            .Select(v => v.StockQuantity)
            .SingleAsync();
    }
}

// Các class test ghi [Collection(nameof(DatabaseCollection))] thì dùng chung một TestDatabase
// và chạy lần lượt, để không có hai nơi cùng xóa và tạo database.
[CollectionDefinition(nameof(DatabaseCollection))]
public class DatabaseCollection : ICollectionFixture<TestDatabase>;
