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

    public ProductManagementService(AppDbContext db, ProductImageStorage imageStorage)
    {
        _db = db;
        _imageStorage = imageStorage;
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

        // Một lần SaveChanges là một transaction: phân loại lỗi thì sản phẩm cũng không được tạo.
        var result = await TrySaveAsync();
        return (result, result == ProductSaveResult.Success ? product.Id : 0);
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
        return await TrySaveAsync();
    }

    public async Task<ProductSaveResult> AddVariantAsync(int productId, SaveVariantRequest request)
    {
        // Sản phẩm không bao giờ bị xóa hẳn, nên kiểm tra trước ở đây là đủ an toàn.
        if (!await _db.Products.AnyAsync(p => p.Id == productId))
        {
            return ProductSaveResult.ProductNotFound;
        }

        var variant = ToVariant(request);
        variant.ProductId = productId;
        _db.ProductVariants.Add(variant);
        return await TrySaveAsync();
    }

    public async Task<ProductSaveResult> UpdateVariantAsync(
        int productId, int variantId, UpdateVariantRequest request)
    {
        // Tìm theo cả hai Id, để không sửa nhầm phân loại của sản phẩm khác.
        var variant = await _db.ProductVariants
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
        await _db.SaveChangesAsync();

        // Xóa ảnh cũ sau cùng: nếu lưu database bị lỗi thì sản phẩm vẫn còn ảnh cũ.
        _imageStorage.Delete(oldImageUrl);
        return ProductSaveResult.Success;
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
