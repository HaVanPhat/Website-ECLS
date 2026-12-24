using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API xem sản phẩm cho khách, không cần đăng nhập.
[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _productService;

    public ProductsController(ProductService productService)
    {
        _productService = productService;
    }

    // FromQuery: lấy điều kiện từ phần sau dấu ? trên địa chỉ, vì GET không gửi kèm nội dung.
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetList([FromQuery] ProductQuery query)
    {
        return await _productService.GetListAsync(query);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDetailDto>> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product == null)
        {
            return Problem(detail: "Không tìm thấy sản phẩm.", statusCode: StatusCodes.Status404NotFound);
        }

        return product;
    }
}
