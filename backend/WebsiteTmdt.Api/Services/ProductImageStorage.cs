namespace WebsiteTmdt.Api.Services;

// Nơi cất ảnh sản phẩm. Cách kiểm tra, lưu và xóa ảnh nằm trong ImageStorage.
public class ProductImageStorage : ImageStorage
{
    // Mọi ảnh đều có địa chỉ bắt đầu bằng phần này, ví dụ /uploads/products/abc.jpg
    public const string BaseUrl = "/uploads/products";

    public ProductImageStorage(IConfiguration configuration, IWebHostEnvironment environment)
        : base(configuration, environment, "products", BaseUrl)
    {
    }
}
