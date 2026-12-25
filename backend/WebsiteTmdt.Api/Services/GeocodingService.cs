using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using WebsiteTmdt.Api.Dtos;

namespace WebsiteTmdt.Api.Services;

// Đổi tọa độ thành địa chỉ và ngược lại bằng Nominatim, dịch vụ miễn phí của OpenStreetMap.
// Chỉ gửi tọa độ hoặc địa chỉ khách gõ, không gửi tên, số điện thoại hay tài khoản của khách.
// Quy định sử dụng: https://operations.osmfoundation.org/policies/nominatim/
public class GeocodingService
{
    // Nominatim cho tối đa 1 lượt mỗi giây, tính cho cả website chứ không phải từng khách.
    // Vì vậy các biến này là static: mọi request dùng chung một hàng đợi.
    private static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1.1);
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(5);
    private static readonly SemaphoreSlim Gate = new(1, 1);
    // Bỏ tối đa 2 phần đầu của địa chỉ khi tìm, ví dụ "Số 5" và "tầng 2".
    private const int MaxSearches = 3;

    // Nominatim xếp hạng nơi tìm được: 8 là tỉnh, 12 trở lên là phường, xã, đường, số nhà.
    // Chỉ khớp tới tỉnh thì ghim sẽ nằm giữa tỉnh, không giao hàng được, nên coi như không tìm thấy.
    private const int MinPlaceRank = 12;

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

        // Không có địa chỉ ở đó (ví dụ ngoài biển) thì Nominatim không trả display_name.
        var place = await GetAsync<NominatimPlace>($"reverse?format=jsonv2&lat={lat}&lon={lon}&accept-language=vi");
        return place?.DisplayName;
    }

    // Trả null khi không tìm được vị trí hoặc dịch vụ đang lỗi.
    public async Task<LocationDto?> FindLocationAsync(string address)
    {
        var parts = address.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Bản đồ thường không có số nhà hay số tầng, nên tìm cả câu không thấy thì bỏ dần phần đầu.
        // Luôn giữ ít nhất 2 phần cuối, để không ghim vào một nơi quá rộng.
        var searches = Math.Clamp(parts.Length - 1, 1, MaxSearches);
        for (var skip = 0; skip < searches; skip++)
        {
            // Bản đồ ghi số nhà là "79", không phải "Số 79".
            var text = Regex.Replace(string.Join(", ", parts.Skip(skip)), @"^số\s+(?=\d)", "", RegexOptions.IgnoreCase);
            var places = await GetAsync<List<NominatimPlace>>(
                $"search?format=jsonv2&limit=1&countrycodes=vn&accept-language=vi&q={Uri.EscapeDataString(text)}");

            // null là dịch vụ đang lỗi, tìm tiếp cũng không được.
            if (places == null)
            {
                return null;
            }

            var place = places.FirstOrDefault(p => p.PlaceRank >= MinPlaceRank);
            if (place != null)
            {
                return new LocationDto
                {
                    Latitude = Math.Round(decimal.Parse(place.Lat!, CultureInfo.InvariantCulture), 6),
                    Longitude = Math.Round(decimal.Parse(place.Lon!, CultureInfo.InvariantCulture), 6)
                };
            }
        }

        return null;
    }

    // Mọi lượt gọi Nominatim đi qua đây, để nhớ kết quả và giữ đúng giới hạn. Trả null khi dịch vụ lỗi.
    private async Task<T?> GetAsync<T>(string url) where T : class
    {
        // Nominatim yêu cầu nhớ kết quả, không hỏi lại cùng một câu.
        var cacheKey = $"nominatim:{url}";
        if (_cache.TryGetValue(cacheKey, out T? cached))
        {
            return cached;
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
            var result = await _httpClient.GetFromJsonAsync<T>(url);
            _cache.Set(cacheKey, result, TimeSpan.FromDays(1));
            return result;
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

    private class NominatimPlace
    {
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        // Nominatim trả tọa độ dạng chữ, ví dụ "21.0283077".
        [JsonPropertyName("lat")]
        public string? Lat { get; set; }

        [JsonPropertyName("lon")]
        public string? Lon { get; set; }

        [JsonPropertyName("place_rank")]
        public int PlaceRank { get; set; }
    }
}
