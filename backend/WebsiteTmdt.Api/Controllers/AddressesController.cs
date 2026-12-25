using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// API sổ địa chỉ. Chỉ vai trò Customer gọi được, và chỉ thấy địa chỉ của chính mình.
[Authorize(Roles = AppRoles.Customer)]
[ApiController]
[Route("api/addresses")]
public class AddressesController : ControllerBase
{
    private readonly AddressService _addressService;

    public AddressesController(AddressService addressService)
    {
        _addressService = addressService;
    }

    // Lấy Id khách từ vé đăng nhập, không nhận từ frontend, để không ai xem hay sửa sổ của người khác.
    private int CurrentUserId => int.Parse(User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<ActionResult<List<AddressDto>>> GetAll()
    {
        return await _addressService.GetAllAsync(CurrentUserId);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Create(SaveAddressRequest request)
    {
        await _addressService.CreateAsync(CurrentUserId, request);
        return NoContent();
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, SaveAddressRequest request)
    {
        return ToResponse(await _addressService.UpdateAsync(CurrentUserId, id, request));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id)
    {
        return ToResponse(await _addressService.DeleteAsync(CurrentUserId, id));
    }

    [HttpPut("{id:int}/default")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetDefault(int id)
    {
        return ToResponse(await _addressService.SetDefaultAsync(CurrentUserId, id));
    }

    private IActionResult ToResponse(bool found)
    {
        return found
            ? NoContent()
            : Problem(detail: "Không tìm thấy địa chỉ.", statusCode: StatusCodes.Status404NotFound);
    }
}
