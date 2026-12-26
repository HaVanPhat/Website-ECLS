using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Kết quả khi lưu sản phẩm. Chi tiết hơn ServiceResult để báo đúng lỗi cho nhân viên.
public enum ProductSaveResult
{
    Success,
    ProductNotFound,
    VariantNotFound,
    CategoryNotFound,
    DuplicateVariantName,
    StaleData,
    ImageTooLarge,
    InvalidImage
}

// Logic quản lý sản phẩm cho nhân viên. Tách khỏi ProductService vì bên đó luôn giấu hàng đã ẩn,
// còn ở đây phải thấy hết thì mới hiện lại được.
public class ProductManagementService
{
    // Giống ProductService: tìm không phân biệt hoa thường và dấu.
    private const string SearchCollation = "Latin1_General_100_CI_AI";

    private readonly AppDbContext _db;
    private readonly ProductImageStorage _imageStorage;
    private readonly ActivityLogger _activityLogger;

    public ProductManagementService(
        AppDbContext db, ProductImageStorage imageStorage, ActivityLogger activityLogger)
    {
        _db = db;
        _imageStorage = imageStorage;
        _activityLogger = activityLogger;
    }

    public async Task<PagedResult<ManageProductListItemDto>> GetListAsync(ProductQuery query)
    {
        var products = _db.Products.AsQueryable();

        if (query.CategoryId != null)
        {
            products = products.Where(p => p.CategoryId == query.CategoryId);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var keyword = query.Search.Trim();
            products = products.Where(p =>
                EF.Functions.Collate(p.Name, SearchCollation).Contains(keyword));
        }

        var totalItems = await products.CountAsync();

        var items = await products
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new ManageProductListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                CategoryName = p.Category.Name,
                Unit = p.Unit,
                ImageUrl = p.ImageUrl,
                IsHidden = p.IsHidden,
                VariantCount = p.Variants.Count,
                MinPrice = p.Variants.Min(v => v.Price),
                MaxPrice = p.Variants.Max(v => v.Price),
                TotalStock = p.Variants.Sum(v => v.StockQuantity)
            })
            .ToListAsync();

        return new PagedResult<ManageProductListItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = totalItems
        };
    }

    // Trả null khi không tìm thấy.
    public async Task<ManageProductDetailDto?> GetByIdAsync(int id)
    {
        return await _db.Products
            .Where(p => p.Id == id)
            .Select(p => new ManageProductDetailDto
            {
                Id = p.Id,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                Name = p.Name,
                Description = p.Description,
                ProducerName = p.ProducerName,
                Unit = p.Unit,
                ImageUrl = p.ImageUrl,
                IsHidden = p.IsHidden,
                CreatedAt = p.CreatedAt,
                Variants = p.Variants
                    .OrderBy(v => v.Price)
                    .ThenBy(v => v.Id)
                    .Select(v => new ManageProductVariantDto
                    {
                        Id = v.Id,
                        Name = v.Name,
                        Price = v.Price,
                        StockQuantity = v.StockQuantity,
                        IsHidden = v.IsHidden,
                        RowVersion = v.RowVersion
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    // Trả kèm Id của sản phẩm mới. Khi có lỗi thì Id là 0.
    public async Task<(ProductSaveResult Result, int Id)> CreateAsync(CreateProductRequest request)
    {
        // Các dấu ! là an toàn: ô bắt buộc mà bỏ trống thì đã bị chặn bằng lỗi 400 từ trước.
        var product = new Product
        {
            CategoryId = request.CategoryId!.Value,
            Name = request.Name.Trim(),
            Description = CleanDescription(request.Description),
            ProducerName = request.ProducerName.Trim(),
            Unit = request.Unit.Trim(),
            Variants = request.Variants.Select(ToVariant).ToList()
        };
        _db.Products.Add(product);

        // Phải lưu sản phẩm trước mới có Id để ghi nhật ký, nên gộp hai lần lưu vào một transaction.
        // Phân loại lỗi thì sản phẩm cũng không được tạo.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var result = await TrySaveAsync();
        if (result != ProductSaveResult.Success)
        {
            return (result, 0);
        }

        _activityLogger.Add(ActivityAction.ProductCreated, product.Id, product.Name);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (result, product.Id);
    }

    // Chỉ sửa thông tin chung. Giá và tồn kho sửa ở từng phân loại.
    public async Task<ProductSaveResult> UpdateAsync(int id, UpdateProductRequest request)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null)
        {
            return ProductSaveResult.ProductNotFound;
        }

        product.CategoryId = request.CategoryId!.Value;
        product.Name = request.Name.Trim();
        product.Description = CleanDescription(request.Description);
        product.ProducerName = request.ProducerName.Trim();
        product.Unit = request.Unit.Trim();
        product.IsHidden = request.IsHidden!.Value;
        LogProductChanges(product);
        return await TrySaveAsync();
    }

    public async Task<ProductSaveResult> AddVariantAsync(int productId, SaveVariantRequest request)
    {
        // Sản phẩm không bao giờ bị xóa hẳn, nên kiểm tra trước ở đây là đủ an toàn.
        var productName = await _db.Products
            .Where(p => p.Id == productId)
            .Select(p => p.Name)
            .FirstOrDefaultAsync();
        if (productName == null)
        {
            return ProductSaveResult.ProductNotFound;
        }

        var variant = ToVariant(request);
        variant.ProductId = productId;
        _db.ProductVariants.Add(variant);
        _activityLogger.Add(ActivityAction.VariantCreated, productId,
            $"{productName}, {variant.Name}: giá {FormatNumber(variant.Price)} đ, tồn kho {FormatNumber(variant.StockQuantity)}");
        return await TrySaveAsync();
    }

    public async Task<ProductSaveResult> UpdateVariantAsync(
        int productId, int variantId, UpdateVariantRequest request)
    {
        // Tìm theo cả hai Id, để không sửa nhầm phân loại của sản phẩm khác.
        var variant = await _db.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.ProductId == productId);
        if (variant == null)
        {
            return ProductSaveResult.VariantNotFound;
        }

        // So với bản nhân viên thấy lúc mở form, không phải bản vừa đọc ở trên.
        // Nếu khách vừa mua làm tồn kho đổi, hai giá trị khác nhau và EF Core sẽ từ chối lưu.
        _db.Entry(variant).Property(v => v.RowVersion).OriginalValue = request.RowVersion!;

        variant.Name = request.Name.Trim();
        variant.Price = request.Price!.Value;
        variant.StockQuantity = request.StockQuantity!.Value;
        variant.IsHidden = request.IsHidden!.Value;
        LogVariantChanges(variant);
        return await TrySaveAsync();
    }

    // Mỗi sản phẩm có một ảnh, nên tải ảnh mới là thay ảnh cũ.
    public async Task<ProductSaveResult> UpdateImageAsync(int id, IFormFile file)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null)
        {
            return ProductSaveResult.ProductNotFound;
        }

        if (file.Length > ProductImageStorage.MaxMegabytes * 1024 * 1024)
        {
            return ProductSaveResult.ImageTooLarge;
        }

        var newImageUrl = await _imageStorage.SaveAsync(file);
        if (newImageUrl == null)
        {
            return ProductSaveResult.InvalidImage;
        }

        var oldImageUrl = product.ImageUrl;
        product.ImageUrl = newImageUrl;
        _activityLogger.Add(ActivityAction.ProductImageChanged, id, product.Name);
        await _db.SaveChangesAsync();

        // Xóa ảnh cũ sau cùng: nếu lưu database bị lỗi thì sản phẩm vẫn còn ảnh cũ.
        _imageStorage.Delete(oldImageUrl);
        return ProductSaveResult.Success;
    }

    // Bấm lưu mà không đổi gì thì không ghi. Ẩn, hiện là hành động riêng để lọc được trên trang Lịch sử.
    private void LogProductChanges(Product product)
    {
        // EF Core nhớ giá trị lúc đọc từ database, nên so được cũ với mới mà không phải chép lại từng ô.
        var entry = _db.Entry(product);
        var changes = new List<string>();
        AddChange(changes, "tên", entry.Property(p => p.Name).OriginalValue, product.Name);
        AddChange(changes, "cơ sở sản xuất", entry.Property(p => p.ProducerName).OriginalValue, product.ProducerName);
        AddChange(changes, "đơn vị tính", entry.Property(p => p.Unit).OriginalValue, product.Unit);
        // Mô tả thường dài và danh mục chỉ có mã, nên chỉ ghi là đã đổi.
        if (entry.Property(p => p.CategoryId).OriginalValue != product.CategoryId)
        {
            changes.Add("đổi danh mục");
        }

        if (entry.Property(p => p.Description).OriginalValue != product.Description)
        {
            changes.Add("sửa mô tả");
        }

        if (changes.Count > 0)
        {
            _activityLogger.Add(ActivityAction.ProductUpdated, product.Id,
                $"{product.Name}: {string.Join(", ", changes)}");
        }

        if (entry.Property(p => p.IsHidden).OriginalValue != product.IsHidden)
        {
            _activityLogger.Add(
                product.IsHidden ? ActivityAction.ProductHidden : ActivityAction.ProductShown,
                product.Id, product.Name);
        }
    }

    private void LogVariantChanges(ProductVariant variant)
    {
        var entry = _db.Entry(variant);
        var changes = new List<string>();
        AddChange(changes, "tên", entry.Property(v => v.Name).OriginalValue, variant.Name);
        AddChange(changes, "giá",
            FormatNumber(entry.Property(v => v.Price).OriginalValue), FormatNumber(variant.Price));
        AddChange(changes, "tồn kho",
            FormatNumber(entry.Property(v => v.StockQuantity).OriginalValue), FormatNumber(variant.StockQuantity));
        if (entry.Property(v => v.IsHidden).OriginalValue != variant.IsHidden)
        {
            changes.Add(variant.IsHidden ? "ẩn phân loại" : "hiện phân loại");
        }

        if (changes.Count > 0)
        {
            _activityLogger.Add(ActivityAction.VariantUpdated, variant.ProductId,
                $"{variant.Product.Name}, {variant.Name}: {string.Join(", ", changes)}");
        }
    }

    // Ví dụ "giá 50.000 → 60.000".
    private static void AddChange(List<string> changes, string label, string oldValue, string newValue)
    {
        if (oldValue != newValue)
        {
            changes.Add($"{label} {oldValue} → {newValue}");
        }
    }

    // 50000 thành "50.000", viết kiểu Việt Nam dù máy chủ đặt ngôn ngữ nào.
    private static string FormatNumber(decimal value)
    {
        return value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
    }

    private static ProductVariant ToVariant(SaveVariantRequest request)
    {
        return new ProductVariant
        {
            Name = request.Name.Trim(),
            Price = request.Price!.Value,
            StockQuantity = request.StockQuantity!.Value
        };
    }

    // Ô mô tả chỉ có khoảng trắng thì coi như không nhập.
    private static string? CleanDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    // Để database phát hiện lỗi, vì nếu tự kiểm tra trước thì vẫn có thể lọt
    // khi hai người cùng bấm lưu một lúc.
    private async Task<ProductSaveResult> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return ProductSaveResult.Success;
        }
        // Phải đứng trước, vì đây là một loại con của DbUpdateException.
        catch (DbUpdateConcurrencyException)
        {
            return ProductSaveResult.StaleData;
        }
        // 2601, 2627: trùng giá trị unique, ở đây là tên phân loại trong cùng sản phẩm.
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ProductSaveResult.DuplicateVariantName;
        }
        // 547: vi phạm khóa ngoại, tức là danh mục không tồn tại.
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return ProductSaveResult.CategoryNotFound;
        }
    }
}
