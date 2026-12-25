using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using WebsiteTmdt.Api.Services;

namespace WebsiteTmdt.Api.Tests;

// Dùng máy chủ giả, nên test không gọi Nominatim thật và chạy được khi không có mạng.
public class GeocodingServiceTests
{
    [Fact]
    public async Task GetAddress_ReturnsAddressAndSendsOnlyCoordinates()
    {
        var server = new FakeServer(HttpStatusCode.OK, """{"display_name":"Phường Test, Thái Nguyên"}""");

        Assert.Equal("Phường Test, Thái Nguyên", await CreateService(server).GetAddressAsync(21.5942m, 105.8482m));
        Assert.Equal(
            "/reverse?format=jsonv2&lat=21.59420&lon=105.84820&accept-language=vi", server.Requests.Single());
    }

    [Fact]
    public async Task GetAddress_SamePlaceTwice_CallsServerOnce()
    {
        var server = new FakeServer(HttpStatusCode.OK, """{"display_name":"Phường Test"}""");
        var service = CreateService(server);

        await service.GetAddressAsync(21.1m, 105.1m);
        await service.GetAddressAsync(21.1m, 105.1m);

        Assert.Single(server.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, """{"error":"Unable to geocode"}""")]
    [InlineData(HttpStatusCode.OK, "không phải JSON")]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    public async Task GetAddress_NotFoundOrServerError_ReturnsNull(HttpStatusCode status, string body)
    {
        Assert.Null(await CreateService(new FakeServer(status, body)).GetAddressAsync(0, 0));
    }

    [Fact]
    public async Task GetAddress_ManyAtOnce_KeepsOneSecondBetweenCalls()
    {
        var server = new FakeServer(HttpStatusCode.OK, """{"display_name":"Phường Test"}""");
        // Mỗi request có một service riêng, giống lúc nhiều khách cùng bấm.
        await Task.WhenAll(
            CreateService(server).GetAddressAsync(1, 1),
            CreateService(server).GetAddressAsync(2, 2),
            CreateService(server).GetAddressAsync(3, 3));

        Assert.Equal(3, server.Times.Count);
        Assert.True(server.Times[1] - server.Times[0] >= TimeSpan.FromSeconds(1));
        Assert.True(server.Times[2] - server.Times[1] >= TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task FindLocation_DropsHouseDetailsUntilFound()
    {
        // Máy chủ giả chỉ biết tên phố, giống bản đồ thật thường thiếu số nhà.
        var server = new FakeServer(HttpStatusCode.OK, "[]")
        {
            BodyFor = query => query.StartsWith("Phố Test") ? Place(26) : "[]"
        };

        var location = await CreateService(server).FindLocationAsync("Số 5, tầng 2, Phố Test, Phường Test, Hà Nội");

        Assert.Equal(21.028308m, location!.Latitude);
        Assert.Equal(105.854362m, location.Longitude);
        // "Số 5" được đổi thành "5", rồi bỏ dần từng phần đầu.
        Assert.Equal(
            ["5, tầng 2, Phố Test, Phường Test, Hà Nội", "tầng 2, Phố Test, Phường Test, Hà Nội", "Phố Test, Phường Test, Hà Nội"],
            server.Queries);
    }

    [Fact]
    public async Task FindLocation_KeepsLastTwoParts()
    {
        var server = new FakeServer(HttpStatusCode.OK, "[]");

        Assert.Null(await CreateService(server).FindLocationAsync("Phố Không Có, Hà Nội"));
        // Không tìm tiếp chỉ với "Hà Nội", vì ghim sẽ nằm giữa thành phố.
        Assert.Single(server.Queries);
    }

    [Fact]
    public async Task FindLocation_OnlyProvinceMatches_ReturnsNull()
    {
        Assert.Null(await CreateService(new FakeServer(HttpStatusCode.OK, Place(8))).FindLocationAsync("Thái Nguyên"));
    }

    [Fact]
    public async Task FindLocation_ServerError_StopsImmediately()
    {
        var server = new FakeServer(HttpStatusCode.ServiceUnavailable, "");

        Assert.Null(await CreateService(server).FindLocationAsync("Số 1, Phố Test, Phường Test, Hà Nội"));
        Assert.Single(server.Requests);
    }

    private static string Place(int rank) =>
        $$"""[{"lat":"21.0283077","lon":"105.8543624","place_rank":{{rank}},"display_name":"Test"}]""";

    private static GeocodingService CreateService(FakeServer server) => new(
        new HttpClient(server) { BaseAddress = new Uri("https://nominatim.test/") },
        new MemoryCache(new MemoryCacheOptions()),
        NullLogger<GeocodingService>.Instance);

    private class FakeServer(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];
        public List<string> Queries { get; } = [];

        // Đặt hàm này khi muốn trả lời khác nhau tùy câu tìm kiếm.
        public Func<string, string>? BodyFor { get; init; }
        public List<DateTime> Times { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.PathAndQuery);
            Times.Add(DateTime.UtcNow);
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query)["q"] ?? "";
            Queries.Add(query);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(BodyFor?.Invoke(query) ?? body, Encoding.UTF8, "application/json")
            });
        }
    }
}
