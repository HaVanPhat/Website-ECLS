namespace WebsiteTmdt.Api.Services;

// Database lưu giờ UTC, còn người dùng chọn ngày theo giờ Việt Nam. Phép đổi đặt một chỗ để dùng chung.
public static class VietnamTime
{
    // Việt Nam luôn hơn giờ UTC 7 tiếng, không có giờ mùa hè.
    public const int Hours = 7;

    // 0 giờ của một ngày ở Việt Nam, đổi ra giờ UTC. Ví dụ 0 giờ ngày 26 là 17 giờ ngày 25.
    public static DateTime StartOfDayUtc(DateOnly date)
    {
        return date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-Hours);
    }

    // Chiều ngược lại: một thời điểm UTC là ngày nào ở Việt Nam.
    public static DateOnly ToDate(DateTime utc)
    {
        return DateOnly.FromDateTime(utc.AddHours(Hours));
    }
}
