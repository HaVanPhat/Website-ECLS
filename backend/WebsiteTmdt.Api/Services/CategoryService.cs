using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Services;

// Logic nghiệp vụ của danh mục. Không biết gì về HTTP, phần đó là việc của controller.
public class CategoryService
{
    private readonly AppDbContext _db;
    private readonly ActivityLogger _activityLogger;

    public CategoryService(AppDbContext db, ActivityLogger activityLogger)
    {
        _db = db;
        _activityLogger = activityLogger;
    }

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .ToListAsync();
    }

    // Trả null khi không tìm thấy.
    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        return await _db.Categories
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .FirstOrDefaultAsync();
    }

    // Trả null khi trùng tên.
    public async Task<CategoryDto?> CreateAsync(SaveCategoryRequest request)
    {
        var category = new Category { Name = request.Name.Trim() };
        _db.Categories.Add(category);

        // Phải lưu danh mục trước mới có Id để ghi nhật ký, nên gộp hai lần lưu vào một transaction.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (!await TrySaveAsync())
        {
            return null;
        }

        _activityLogger.Add(ActivityAction.CategoryCreated, category.Id, category.Name);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new CategoryDto { Id = category.Id, Name = category.Name };
    }

    public async Task<ServiceResult> UpdateAsync(int id, SaveCategoryRequest request)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return ServiceResult.NotFound;
        }

        var oldName = category.Name;
        category.Name = request.Name.Trim();
        if (category.Name != oldName)
        {
            _activityLogger.Add(ActivityAction.CategoryRenamed, id, $"{oldName} → {category.Name}");
        }

        return await TrySaveAsync() ? ServiceResult.Success : ServiceResult.Conflict;
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return ServiceResult.NotFound;
        }

        _db.Categories.Remove(category);
        _activityLogger.Add(ActivityAction.CategoryDeleted, id, category.Name);
        return await TrySaveAsync() ? ServiceResult.Success : ServiceResult.Conflict;
    }

    // Để database phát hiện trùng tên hoặc còn sản phẩm, vì nếu tự kiểm tra trước
    // thì vẫn có thể lọt khi hai người cùng bấm lưu một lúc.
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        // 2601, 2627: trùng giá trị unique. 547: vi phạm khóa ngoại.
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            return false;
        }
    }
}
