using System.ComponentModel.DataAnnotations;

namespace WebsiteTmdt.Api.Dtos;

// Thông tin để hiện trang cá nhân của người đang đăng nhập.
public class ProfileDto
{
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string? AvatarUrl { get; set; }
    public required string? Bio { get; set; }
    public required DateTime CreatedAt { get; set; }

    // true là khách khác xem được sản phẩm mình đã mua.
    public required bool ShowPurchases { get; set; }

    // false là tài khoản tạo bằng Google và chưa đặt mật khẩu. Khi đó trang không hỏi mật khẩu hiện tại.
    public required bool HasPassword { get; set; }
}

// Không có email. Email là tên đăng nhập nên không cho đổi.
public class UpdateProfileRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";

    [MaxLength(300, ErrorMessage = "Giới thiệu tối đa 300 ký tự.")]
    public string? Bio { get; set; }

    // Không gửi lên thì là false, tức là không hiện.
    public bool ShowPurchases { get; set; }
}

// Những gì người khác được thấy. Tách riêng khỏi ProfileDto để không lỡ trả thừa:
// không có email, vai trò, số điện thoại, địa chỉ, mã đơn hay số tiền.
public class PublicProfileDto
{
    public required int Id { get; set; }
    public required string FullName { get; set; }
    public required string? AvatarUrl { get; set; }
    public required string? Bio { get; set; }

    // Chỉ có ngày, không có giờ.
    public required DateOnly JoinedOn { get; set; }

    // null là chủ trang không cho xem, danh sách rỗng là cho xem nhưng chưa mua gì.
    public required List<PurchasedProductDto>? Purchases { get; set; }
}

public class PurchasedProductDto
{
    public required int ProductId { get; set; }
    public required string Name { get; set; }
    public required string? ImageUrl { get; set; }

    // Ngày đặt của lần mua gần nhất.
    public required DateOnly PurchasedOn { get; set; }
}

public class ChangePasswordRequest
{
    // Không bắt buộc ở đây, vì tài khoản Google chưa có mật khẩu. AuthService kiểm tra tiếp.
    public string? CurrentPassword { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu tối đa 100 ký tự.")]
    public string NewPassword { get; set; } = "";
}
