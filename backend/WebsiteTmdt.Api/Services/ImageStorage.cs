using Microsoft.Extensions.FileProviders;

namespace WebsiteTmdt.Api.Services;

// Phần chung của việc cất file ảnh trên ổ đĩa. Database chỉ lưu đường dẫn mà SaveAsync trả về.
// abstract: không dùng trực tiếp, mỗi loại ảnh có class con riêng cho biết ảnh nằm ở thư mục nào.
// Tách riêng để sau này đổi sang lưu trên cloud thì chỉ sửa file này.
public abstract class ImageStorage
{
    public const int MaxMegabytes = 5;

    private readonly string _folder;
    private readonly string _baseUrl;

    protected ImageStorage(
        IConfiguration configuration, IWebHostEnvironment environment, string folderName, string baseUrl)
    {
        _baseUrl = baseUrl;
        // Test đặt "Uploads:Folder" sang thư mục tạm, để không lẫn với ảnh thật.
        var root = configuration["Uploads:Folder"] ?? Path.Combine(environment.ContentRootPath, "uploads");
        _folder = Path.Combine(root, folderName);
        Directory.CreateDirectory(_folder);
    }

    // Cho Program.cs biết lấy file ở đâu khi trình duyệt xin ảnh.
    public IFileProvider FileProvider => new PhysicalFileProvider(_folder);

    // Trả về đường dẫn của ảnh, hoặc null khi file không phải JPG, PNG hay WebP.
    public async Task<string?> SaveAsync(IFormFile file)
    {
        await using var input = file.OpenReadStream();

        var header = new byte[12];
        var length = await input.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        var extension = GetImageExtension(header.AsSpan(0, length));
        if (extension == null)
        {
            return null;
        }

        // Không dùng tên file gốc: tên có thể trùng nhau hoặc chứa đường dẫn nguy hiểm.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        input.Position = 0;
        await using var output = File.Create(Path.Combine(_folder, fileName));
        await input.CopyToAsync(output);
        return $"{_baseUrl}/{fileName}";
    }

    // Bỏ qua ảnh không do class này lưu, ví dụ đường dẫn tới trang web khác.
    public void Delete(string? imageUrl)
    {
        if (imageUrl != null && imageUrl.StartsWith(_baseUrl + "/"))
        {
            // GetFileName bỏ hết phần thư mục, nên không thể xóa nhầm file ở chỗ khác.
            File.Delete(Path.Combine(_folder, Path.GetFileName(imageUrl)));
        }
    }

    // Xem các byte đầu của file, vì đuôi file thì ai cũng đổi được. Mỗi loại ảnh có phần đầu riêng.
    private static string? GetImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith<byte>([0xFF, 0xD8, 0xFF]))
        {
            return ".jpg";
        }

        if (header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ".png";
        }

        // WebP: chữ "RIFF", 4 byte độ dài, rồi chữ "WEBP".
        if (header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
