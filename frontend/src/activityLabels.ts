import type { ActivityAction } from './types.ts'

// Chữ tiếng Việt của từng hành động, dùng cho cả bộ lọc và bảng. Thứ tự ở đây là thứ tự trong ô chọn.
export const activityLabels: Record<ActivityAction, string> = {
  OrderPlaced: 'Đặt đơn hàng',
  OrderConfirmed: 'Xác nhận đơn hàng',
  OrderShipping: 'Giao đơn hàng',
  OrderCompleted: 'Hoàn thành đơn hàng',
  OrderCancelled: 'Hủy đơn hàng',
  ProductCreated: 'Thêm sản phẩm',
  ProductUpdated: 'Sửa thông tin sản phẩm',
  ProductHidden: 'Ẩn sản phẩm',
  ProductShown: 'Hiện sản phẩm',
  ProductImageChanged: 'Đổi ảnh sản phẩm',
  VariantCreated: 'Thêm phân loại',
  VariantUpdated: 'Sửa phân loại, giá, tồn kho',
  CategoryCreated: 'Thêm danh mục',
  CategoryRenamed: 'Đổi tên danh mục',
  CategoryDeleted: 'Xóa danh mục',
  Registered: 'Đăng ký tài khoản',
  LoggedIn: 'Đăng nhập',
  StaffCreated: 'Tạo tài khoản nhân viên',
  AccountLocked: 'Khóa tài khoản',
  AccountUnlocked: 'Mở khóa tài khoản',
  AccountPromoted: 'Đưa khách lên nhân viên',
  AccountDemoted: 'Gỡ quyền nhân viên',
}
