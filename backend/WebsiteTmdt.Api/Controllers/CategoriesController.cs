using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Ai cũng xem được. Thêm, sửa, xóa cần vai trò Staff; quản trị viên cũng có vai trò này.
[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private const string NotFoundMessage = "Không tìm thấy danh mục.";
    private const string DuplicateMessage = "Tên danh mục đã tồn tại.";

    private readonly CategoryService _categoryService;

    public CategoriesController(CategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        return await _categoryService.GetAllAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category == null)
        {
            return Problem(detail: NotFoundMessage, statusCode: StatusCodes.Status404NotFound);
        }

        return category;
    }

    [Authorize(Roles = AppRoles.Staff)]
    [HttpPost]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryDto>> Create(SaveCategoryRequest request)
    {
        var category = await _categoryService.CreateAsync(request);
        if (category == null)
        {
            return Problem(detail: DuplicateMessage, statusCode: StatusCodes.Status409Conflict);
        }

        // 201 kèm địa chỉ để xem danh mục vừa tạo.
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    [Authorize(Roles = AppRoles.Staff)]
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, SaveCategoryRequest request)
    {
        var result = await _categoryService.UpdateAsync(id, request);
        return ToResponse(result, DuplicateMessage);
    }

    [Authorize(Roles = AppRoles.Staff)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        return ToResponse(result, "Không xóa được vì danh mục vẫn còn sản phẩm.");
    }

    private IActionResult ToResponse(ServiceResult result, string conflictMessage)
    {
        return result switch
        {
            ServiceResult.NotFound => Problem(detail: NotFoundMessage, statusCode: StatusCodes.Status404NotFound),
            ServiceResult.Conflict => Problem(detail: conflictMessage, statusCode: StatusCodes.Status409Conflict),
            _ => NoContent()
        };
    }
}
