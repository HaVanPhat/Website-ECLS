namespace WebsiteTmdt.Api.Services;

// Kết quả của thao tác sửa hoặc xóa, để controller chọn mã HTTP tương ứng.
public enum ServiceResult
{
    Success,
    NotFound,
    Conflict
}
