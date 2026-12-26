using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Dtos;
using WebsiteTmdt.Api.Models;

namespace WebsiteTmdt.Api.Tests;

// Test tải ảnh sản phẩm: gửi file qua API thật rồi mở lại ảnh như trình duyệt.
[Collection(nameof(DatabaseCollection))]
public class ProductImageTests : IClassFixture<ApiFactory>
{
    // Chỉ cần đúng phần đầu file, backend không đọc phần còn lại.
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5];
    private static readonly byte[] JpgBytes = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6, 7, 8, 9];

    private readonly ApiFactory _factory;
    private readonly TestDatabase _database;

    public ProductImageTests(ApiFactory factory, TestDatabase database)
    {
        _factory = factory;
        _database = database;
    }

    [Fact]
    public async Task Upload_SavesImageThatAnyoneCanOpen()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var productId = await AddProductAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await UploadAsync(staff, productId, PngBytes)).StatusCode);

        var imageUrl = await GetImageUrlAsync(staff, productId);
        Assert.EndsWith(".png", imageUrl);
        // Client mới, chưa đăng nhập, giống khách xem hàng.
        Assert.Equal(PngBytes, await _factory.CreateClient().GetByteArrayAsync(imageUrl));
    }

    [Fact]
    public async Task Upload_Again_RemovesOldImage()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var productId = await AddProductAsync();
        await UploadAsync(staff, productId, PngBytes);
        var oldUrl = await GetImageUrlAsync(staff, productId);

        await UploadAsync(staff, productId, JpgBytes);

        var newUrl = await GetImageUrlAsync(staff, productId);
        Assert.Equal(JpgBytes, await staff.GetByteArrayAsync(newUrl));
        Assert.Equal(HttpStatusCode.NotFound, (await staff.GetAsync(oldUrl)).StatusCode);
    }

    // Tên file ghi .png nhưng nội dung là trang web: phải từ chối, không tin tên file.
    [Fact]
    public async Task Upload_FileThatIsNotAnImage_IsRejected()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var productId = await AddProductAsync();

        var response = await UploadAsync(staff, productId, "<script>alert(1)</script>"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await GetImageUrlAsync(staff, productId));
    }

    [Fact]
    public async Task Upload_TooLarge_IsRejected()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);
        var productId = await AddProductAsync();
        var bytes = new byte[5 * 1024 * 1024 + 1];
        PngBytes.CopyTo(bytes, 0);

        Assert.Equal(HttpStatusCode.BadRequest, (await UploadAsync(staff, productId, bytes)).StatusCode);
        Assert.Null(await GetImageUrlAsync(staff, productId));
    }

    [Fact]
    public async Task Upload_ToMissingProduct_Returns404()
    {
        var staff = await _factory.CreateClientWithRolesAsync(AppRoles.Staff);

        Assert.Equal(HttpStatusCode.NotFound, (await UploadAsync(staff, 999_999, PngBytes)).StatusCode);
    }

    private async Task<int> AddProductAsync()
    {
        var variantId = await _database.AddVariantAsync();
        await using var db = _database.CreateContext();
        return await db.ProductVariants.Where(v => v.Id == variantId).Select(v => v.ProductId).SingleAsync();
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, int productId, byte[] bytes)
    {
        // "file" phải trùng tên tham số của controller.
        using var form = new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", "anh.png" } };
        return await client.PutAsync($"/api/admin/products/{productId}/image", form);
    }

    private static async Task<string?> GetImageUrlAsync(HttpClient client, int productId)
    {
        var product = await client.GetFromJsonAsync<ManageProductDetailDto>($"/api/admin/products/{productId}");
        return product!.ImageUrl;
    }
}
