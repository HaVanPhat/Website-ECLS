using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WebsiteTmdt.Api.Data;

// Cột datetime2 của SQL Server không nhớ múi giờ, nên đọc lên chỉ là một con số giờ trơn.
// Lớp này đánh dấu lại đó là giờ UTC. Nhờ vậy JSON có chữ "Z" ở cuối
// và trình duyệt đổi đúng sang giờ Việt Nam. Không làm thay đổi cấu trúc bảng.
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(
        // Lúc ghi: giữ nguyên, vì code luôn dùng DateTime.UtcNow.
        value => value,
        // Lúc đọc: gắn nhãn UTC, không cộng trừ giờ.
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
