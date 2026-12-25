using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Controllers;

// Đi qua backend thay vì để trình duyệt gọi thẳng, để giữ đúng giới hạn số lượt của cả website.
// Phải đăng nhập, nếu không người ngoài có thể dùng nhờ và làm hết lượt.
[Authorize(Roles = AppRoles.Customer)]
[ApiController]
[Route("api/geocoding")]
public class GeocodingController : ControllerBase
{
    private readonly GeocodingService _geocodingService;

    public GeocodingController(GeocodingService geocodingService)
    {
        _geocodingService = geocodingService;
    }

    [HttpGet("reverse")]
    public async Task<ActionResult<ReverseGeocodeDto>> Reverse([FromQuery] ReverseGeocodeQuery query)
    {
        return new ReverseGeocodeDto
        {
            Address = await _geocodingService.GetAddressAsync(query.Latitude!.Value, query.Longitude!.Value)
        };
    }

    [HttpGet("search")]
    public async Task<ActionResult<SearchLocationDto>> Search([FromQuery] SearchLocationQuery query)
    {
        return new SearchLocationDto { Location = await _geocodingService.FindLocationAsync(query.Address) };
    }
}
