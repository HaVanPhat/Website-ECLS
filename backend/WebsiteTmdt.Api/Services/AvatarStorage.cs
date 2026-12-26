namespace WebsiteTmdt.Api.Services;

// Nơi cất ảnh đại diện, tách khỏi thư mục ảnh sản phẩm.
public class AvatarStorage : ImageStorage
{
    public const string BaseUrl = "/uploads/avatars";

    public AvatarStorage(IConfiguration configuration, IWebHostEnvironment environment)
        : base(configuration, environment, "avatars", BaseUrl)
    {
    }
}
