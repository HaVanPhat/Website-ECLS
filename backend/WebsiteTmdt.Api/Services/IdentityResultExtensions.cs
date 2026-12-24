using Microsoft.AspNetCore.Identity;

namespace WebsiteTmdt.Api.Services;

public static class IdentityResultExtensions
{
    // Identity không tự báo lỗi mà trả về kết quả. Quên kiểm tra thì lỗi bị bỏ qua âm thầm,
    // nên những bước bắt buộc phải thành công sẽ gọi hàm này.
    public static void ThrowIfFailed(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
