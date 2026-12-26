using System.IO.Compression;

namespace WebsiteTmdt.Api.Services;

// Nơi cất tài liệu của công việc: file giao việc và file báo cáo. Khác với ảnh: Program.cs không mở thư mục này ra ngoài,
// nên chỉ nhân viên tải được, qua API có kiểm tra quyền.
public class TaskFileStorage
{
    public const int MaxMegabytes = 10;

    private readonly string _folder;

    public TaskFileStorage(IConfiguration configuration, IWebHostEnvironment environment)
    {
        // Test đặt "Uploads:Folder" sang thư mục tạm, để không lẫn với file thật.
        var root = configuration["Uploads:Folder"] ?? Path.Combine(environment.ContentRootPath, "uploads");
        _folder = Path.Combine(root, "tasks");
        Directory.CreateDirectory(_folder);
    }

    // Trả về tên file trên ổ đĩa, hoặc null khi file không phải PDF, Word (.docx) hay Excel (.xlsx).
    public async Task<string?> SaveAsync(IFormFile file)
    {
        await using var input = file.OpenReadStream();

        // Nội dung và đuôi file phải khớp nhau, vì đuôi file thì ai cũng đổi được.
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension == "" || extension != GetDocumentExtension(input))
        {
            return null;
        }

        // Không dùng tên gốc trên ổ đĩa: tên có thể trùng nhau hoặc chứa đường dẫn nguy hiểm.
        var storedName = $"{Guid.NewGuid():N}{extension}";
        input.Position = 0;
        await using var output = File.Create(GetPath(storedName));
        await input.CopyToAsync(output);
        return storedName;
    }

    // Trả null khi file không còn trên ổ đĩa, ví dụ database được chép sang máy khác mà không kèm file.
    public Stream? OpenRead(string storedName)
    {
        var path = GetPath(storedName);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(string? storedName)
    {
        if (storedName != null)
        {
            File.Delete(GetPath(storedName));
        }
    }

    // GetFileName bỏ hết phần thư mục, nên không thể đọc hay xóa nhầm file ở chỗ khác.
    private string GetPath(string storedName)
    {
        return Path.Combine(_folder, Path.GetFileName(storedName));
    }

    // PDF luôn bắt đầu bằng "%PDF-". File Word và Excel thật ra là file nén zip,
    // bên trong có thư mục word hoặc xl.
    private static string? GetDocumentExtension(Stream input)
    {
        var header = new byte[5];
        var length = input.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
        if (header.AsSpan(0, length).SequenceEqual("%PDF-"u8))
        {
            return ".pdf";
        }

        // File zip hợp lệ dài ít nhất 22 byte.
        if (input.Length < 22)
        {
            return null;
        }

        input.Position = 0;
        try
        {
            // Chỉ đọc danh sách tên bên trong, không giải nén.
            using var zip = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Any(e => e.FullName.StartsWith("word/")))
            {
                return ".docx";
            }

            return zip.Entries.Any(e => e.FullName.StartsWith("xl/")) ? ".xlsx" : null;
        }
        catch (InvalidDataException)
        {
            // Không phải file zip.
            return null;
        }
    }
}
