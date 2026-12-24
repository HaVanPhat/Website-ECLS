namespace WebsiteTmdt.Api.Dtos;

// Một trang dữ liệu kèm tổng số, để frontend biết có bao nhiêu trang mà vẽ nút chuyển trang.
// T là kiểu của từng dòng, nhờ vậy sau này danh sách đơn hàng cũng dùng lại được.
public class PagedResult<T>
{
    public required List<T> Items { get; set; }
    public required int Page { get; set; }
    public required int PageSize { get; set; }
    public required int TotalItems { get; set; }

    // Chia lấy phần nguyên và làm tròn lên: 13 sản phẩm, mỗi trang 12 thì cần 2 trang.
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}
