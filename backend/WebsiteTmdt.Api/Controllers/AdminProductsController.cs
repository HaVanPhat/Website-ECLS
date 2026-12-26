using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API quản lý sản phẩm. Đặt Authorize ở class để mọi API bên trong đều cần vai trò Staff,
// không sợ quên từng cái. Quản trị viên cũng có vai trò này.
[Authorize(Roles = AppRoles.Staff)]
[ApiController]
[Route("api/admin/products")]
public class AdminProductsController : ControllerBase
{
    private const string ProductNotFoundMessage = "Không tìm thấy sản phẩm.";

    private readonly ProductManagementService _productManagementService;

    public AdminProductsController(ProductManagementService productManagementService)
    {
        _productManagementService = productManagementService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ManageProductListItemDto>>> GetList([FromQuery] ProductQuery query)
    {
        return await _productManagementService.GetListAsync(query);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ManageProductDetailDto>> GetById(int id)
    {
        var product = await _productManagementService.GetByIdAsync(id);
        if (product == null)
        {
            return Problem(detail: ProductNotFoundMessage, statusCode: StatusCodes.Status404NotFound);
        }

        return product;
    }

    [HttpPost]
    [ProducesResponseType<ManageProductDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ManageProductDetailDto>> Create(CreateProductRequest request)
    {
        var (result, id) = await _productManagementService.CreateAsync(request);
        if (result != ProductSaveResult.Success)
        {
            return ToProblem(result);
        }

        // 201 kèm địa chỉ để xem sản phẩm vừa tạo.
        return CreatedAtAction(nameof(GetById), new { id }, await _productManagementService.GetByIdAsync(id));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, UpdateProductRequest request)
    {
        var result = await _productManagementService.UpdateAsync(id, request);
        return result == ProductSaveResult.Success ? NoContent() : ToProblem(result);
    }

    [HttpPost("{id:int}/variants")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddVariant(int id, SaveVariantRequest request)
    {
        var result = await _productManagementService.AddVariantAsync(id, request);
        return result == ProductSaveResult.Success ? NoContent() : ToProblem(result);
    }

    // Sửa tên, giá, tồn kho và ẩn hoặc hiện của một phân loại.
    [HttpPut("{id:int}/variants/{variantId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateVariant(int id, int variantId, UpdateVariantRequest request)
    {
        var result = await _productManagementService.UpdateVariantAsync(id, variantId, request);
        return result == ProductSaveResult.Success ? NoContent() : ToProblem(result);
    }

    // Nhận file trong form thay vì JSON, vì JSON không chứa được file.
    [HttpPut("{id:int}/image")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateImage(int id, IFormFile file)
    {
        var result = await _productManagementService.UpdateImageAsync(id, file);
        return result == ProductSaveResult.Success ? NoContent() : ToProblem(result);
    }

    // Đổi lỗi nghiệp vụ thành mã HTTP và câu báo cho nhân viên, dùng chung cho mọi thao tác lưu.
    private ObjectResult ToProblem(ProductSaveResult result)
    {
        return result switch
        {
            ProductSaveResult.ProductNotFound => Problem(
                detail: ProductNotFoundMessage, statusCode: StatusCodes.Status404NotFound),
            ProductSaveResult.VariantNotFound => Problem(
                detail: "Không tìm thấy phân loại.", statusCode: StatusCodes.Status404NotFound),
            ProductSaveResult.StaleData => Problem(
                detail: "Phân loại vừa được thay đổi. Hãy tải lại rồi sửa tiếp.",
                statusCode: StatusCodes.Status409Conflict),
            ProductSaveResult.CategoryNotFound => Problem(
                detail: "Danh mục không tồn tại.", statusCode: StatusCodes.Status400BadRequest),
            ProductSaveResult.DuplicateVariantName => Problem(
                detail: "Sản phẩm có hai phân loại trùng tên.", statusCode: StatusCodes.Status409Conflict),
            ProductSaveResult.ImageTooLarge => Problem(
                detail: $"Ảnh tối đa {ProductImageStorage.MaxMegabytes} MB.",
                statusCode: StatusCodes.Status400BadRequest),
            ProductSaveResult.InvalidImage => Problem(
                detail: "Chỉ nhận ảnh JPG, PNG hoặc WebP.", statusCode: StatusCodes.Status400BadRequest),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Chưa có câu báo cho kết quả này.")
        };
    }
}
