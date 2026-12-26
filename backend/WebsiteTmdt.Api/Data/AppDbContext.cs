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
    public DbSet<CustomerAddress> CustomerAddresses { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }
    public DbSet<WorkTask> WorkTasks { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<ConversationMember> ConversationMembers { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<ActivityLog> ActivityLogs { get; set; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Lưu enum bằng chữ (ví dụ "Pending") thay vì số, để mở SSMS đọc được ngay.
        configurationBuilder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<WorkTaskStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ConversationType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AccountRole>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ActivityAction>().HaveConversion<string>().HaveMaxLength(30);

        // Mọi cột thời gian đều là giờ UTC, kể cả cột được để trống.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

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

        // Sổ địa chỉ. Tài khoản chỉ bị khóa, không bị xóa, nên khóa ngoại là Restrict.
        modelBuilder.Entity<CustomerAddress>()
            .HasOne(a => a.Customer)
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Chỉ xét các dòng mặc định, nên mỗi khách có tối đa một địa chỉ mặc định.
        modelBuilder.Entity<CustomerAddress>()
            .HasIndex(a => a.CustomerId, "IX_CustomerAddresses_CustomerId_Default")
            .IsUnique()
            .HasFilter("[IsDefault] = 1");

        // Index thường để tìm nhanh mọi địa chỉ của một khách.
        modelBuilder.Entity<CustomerAddress>().HasIndex(a => a.CustomerId);

        // Đơn hàng: mọi khóa ngoại đều Restrict để không mất lịch sử mua bán.
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .HasOne(i => i.ProductVariant)
            .WithMany()
            .HasForeignKey(i => i.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] >= 0");
            t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
        });

        modelBuilder.Entity<OrderStatusHistory>()
            .HasOne(h => h.Order)
            .WithMany(o => o.StatusHistories)
            .HasForeignKey(h => h.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderStatusHistory>()
            .HasOne(h => h.ChangedBy)
            .WithMany()
            .HasForeignKey(h => h.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Nhật ký hoạt động: không được mất, nên khóa ngoại là Restrict.
        modelBuilder.Entity<ActivityLog>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Trang Lịch sử luôn lọc và sắp xếp theo thời gian.
        modelBuilder.Entity<ActivityLog>().HasIndex(l => l.CreatedAt);

        // Công việc: hai khóa ngoại cùng trỏ tới bảng tài khoản, nên phải chỉ rõ từng cái.
        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.Assignee)
            .WithMany()
            .HasForeignKey(t => t.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Chat: tài khoản chỉ bị khóa, không bị xóa, nên khóa ngoại tới tài khoản là Restrict.
        modelBuilder.Entity<Conversation>()
            .HasOne(c => c.CreatedBy)
            .WithMany()
            .HasForeignKey(c => c.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ConversationMember>()
            .HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        // Xóa nhóm thì thành viên và tin nhắn của nhóm bị xóa theo.
        modelBuilder.Entity<ConversationMember>()
            .HasOne(m => m.Conversation)
            .WithMany(c => c.Members)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Message>()
            .HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Chỉ xét các dòng có DirectKey, vì nhóm và kênh Thông báo để trống cột này.
        modelBuilder.Entity<Conversation>()
            .HasIndex(c => c.DirectKey)
            .IsUnique()
            .HasFilter("[DirectKey] IS NOT NULL");

        // Chỉ xét các dòng loại Announcement, nên cả hệ thống chỉ có một kênh Thông báo.
        modelBuilder.Entity<Conversation>()
            .HasIndex(c => c.Type)
            .IsUnique()
            .HasFilter("[Type] = N'Announcement'");

        // Tạo sẵn kênh Thông báo. Ngày phải cố định, nếu không mỗi lần tạo migration EF Core lại thấy khác.
        modelBuilder.Entity<Conversation>().HasData(new Conversation
        {
            Id = 1,
            Type = ConversationType.Announcement,
            Name = "Thông báo",
            CreatedAt = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
