using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace WebsiteTmdt.Api.Services;

// Đổi tọa độ thành địa chỉ bằng Nominatim, dịch vụ miễn phí của OpenStreetMap.
// Chỉ gửi tọa độ, không gửi tên, số điện thoại hay tài khoản của khách.
// Quy định sử dụng: https://operations.osmfoundation.org/policies/nominatim/
public class GeocodingService
{
    // Nominatim cho tối đa 1 lượt mỗi giây, tính cho cả website chứ không phải từng khách.
    // Vì vậy các biến này là static: mọi request dùng chung một hàng đợi.
    private static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1.1);
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _nextCallAt = DateTime.MinValue;

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GeocodingService> _logger;

    public GeocodingService(HttpClient httpClient, IMemoryCache cache, ILogger<GeocodingService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
    }

    // Trả null khi không tìm được địa chỉ hoặc dịch vụ đang lỗi, để khách tự gõ thay vì bị chặn lại.
    public async Task<string?> GetAddressAsync(decimal latitude, decimal longitude)
    {
        // 5 số lẻ là chính xác khoảng 1 mét. InvariantCulture để luôn dùng dấu chấm, không phải dấu phẩy.
        var lat = latitude.ToString("F5", CultureInfo.InvariantCulture);
        var lon = longitude.ToString("F5", CultureInfo.InvariantCulture);
        var cacheKey = $"geocode:{lat},{lon}";

        // Nominatim yêu cầu nhớ kết quả, không hỏi lại cùng một vị trí.
        if (_cache.TryGetValue(cacheKey, out string? cachedAddress))
        {
            return cachedAddress;
        }

        // Quá đông thì thôi, không bắt khách chờ mãi.
        if (!await Gate.WaitAsync(MaxWait))
        {
            return null;
        }

        try
        {
            var delay = _nextCallAt - DateTime.UtcNow;
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay);
            }

            _nextCallAt = DateTime.UtcNow + MinInterval;
            var result = await _httpClient.GetFromJsonAsync<NominatimResult>(
                $"reverse?format=jsonv2&lat={lat}&lon={lon}&accept-language=vi");

            // Không có địa chỉ ở đó (ví dụ ngoài biển) thì Nominatim không trả display_name.
            _cache.Set(cacheKey, result?.DisplayName, TimeSpan.FromDays(1));
            return result?.DisplayName;
        }
        // Lần lượt là: lỗi mạng hoặc mã lỗi HTTP, quá thời gian chờ, nội dung trả về không đọc được.
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Không gọi được Nominatim.");
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    private class NominatimResult
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
