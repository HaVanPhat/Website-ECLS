namespace WebsiteTmdt.Api.Models;

// Các hành động hiện trên trang Lịch sử. Tên được lưu bằng chữ vào cột Action,
// nên đã có dữ liệu thì không đổi tên, chỉ thêm mới.
public enum ActivityAction
{
    // Tài khoản
    Registered,
    LoggedIn,
    StaffCreated,
    AccountLocked,
    AccountUnlocked,
    AccountPromoted,
    AccountDemoted,
    ProfileUpdated,
    AvatarChanged,
    PasswordChanged,
    PasswordSet,

    // Sản phẩm
    ProductCreated,
    ProductUpdated,
    ProductHidden,
    ProductShown,
    ProductImageChanged,
    VariantCreated,
    VariantUpdated,

    // Danh mục
    CategoryCreated,
    CategoryRenamed,
    CategoryDeleted,

    // Công việc
    TaskCreated,
    TaskUpdated,
    TaskSubmitted,
    TaskReturned,
    TaskApproved,

    // Đơn hàng. Các giá trị này không ghi vào ActivityLogs mà đọc từ OrderStatusHistories.
    OrderPlaced,
    OrderConfirmed,
    OrderShipping,
    OrderCompleted,
    OrderCancelled
}
