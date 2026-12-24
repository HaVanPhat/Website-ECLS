using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Data;

// Cầu nối giữa code C# và database.
// Kế thừa IdentityDbContext để có sẵn các bảng tài khoản và vai trò.
public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Mỗi DbSet ứng với một bảng.
    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<ProductVariant> ProductVariants { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Phải gọi trước, vì Identity cấu hình các bảng của nó trong hàm này.
        base.OnModelCreating(modelBuilder);

        // Mặc định, xóa danh mục sẽ xóa luôn sản phẩm bên trong.
        // Restrict chặn việc đó: danh mục còn sản phẩm thì không xóa được.
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tương tự: sản phẩm còn phân loại thì không xóa được, chỉ ẩn đi.
        modelBuilder.Entity<ProductVariant>()
            .HasOne(v => v.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Lớp chặn cuối ở database, phòng khi code quên kiểm tra số âm.
        modelBuilder.Entity<ProductVariant>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ProductVariants_Price", "[Price] >= 0");
            t.HasCheckConstraint("CK_ProductVariants_StockQuantity", "[StockQuantity] >= 0");
        });
    }
}
