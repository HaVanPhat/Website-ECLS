// Kiểu dữ liệu API trả về. Phải khớp với các DTO trong backend/WebsiteTmdt.Api/Dtos.

export type Category = {
  id: number
  name: string
}

export type ProductListItem = {
  id: number
  name: string
  producerName: string
  unit: string
  imageUrl: string | null
  minPrice: number
  maxPrice: number
  inStock: boolean
}

export type ProductPage = {
  items: ProductListItem[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type ProductVariant = {
  id: number
  name: string
  price: number
  stockQuantity: number
}

export type ProductDetail = {
  id: number
  categoryId: number
  categoryName: string
  name: string
  description: string | null
  producerName: string
  unit: string
  imageUrl: string | null
  variants: ProductVariant[]
}

// Một điểm trên bản đồ: vĩ độ và kinh độ.
export type MapLocation = {
  latitude: number
  longitude: number
}

// Thông tin nhận hàng khách nhập, dùng cho cả sổ địa chỉ và đơn hàng.
export type SaveAddressRequest = {
  receiverName: string
  receiverPhone: string
  receiverAddress: string
  // Số nhà, tầng, phòng. Không bắt buộc.
  addressDetail: string | null
  // Vị trí ghim trên bản đồ, null khi khách chỉ gõ địa chỉ.
  latitude: number | null
  longitude: number | null
}

export type Address = SaveAddressRequest & {
  id: number
  isDefault: boolean
}

// Chỉ có mã phân loại và số lượng, không có giá: backend tự tính tiền từ database.
export type CreateOrderRequest = SaveAddressRequest & {
  note: string
  items: { productVariantId: number; quantity: number }[]
}

// Chỉ nhận đúng 5 chữ này, gõ sai thì TypeScript báo lỗi ngay.
export type OrderStatus = 'Pending' | 'Confirmed' | 'Shipping' | 'Completed' | 'Cancelled'

// Một món trong danh sách đơn, chỉ đủ để hiện "2 gói Chè xanh, 100g".
export type OrderItemSummary = {
  productName: string
  variantName: string
  unit: string
  quantity: number
}

export type OrderListItem = {
  id: number
  status: OrderStatus
  totalAmount: number
  createdAt: string
  items: OrderItemSummary[]
}

export type OrderPage = {
  items: OrderListItem[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type OrderItem = {
  productId: number
  productVariantId: number
  productName: string
  variantName: string
  unit: string
  imageUrl: string | null
  // Giá lúc mua, không phải giá hiện tại.
  unitPrice: number
  quantity: number
  lineTotal: number
}

export type OrderDetail = {
  id: number
  status: OrderStatus
  receiverName: string
  receiverPhone: string
  receiverAddress: string
  addressDetail: string | null
  note: string | null
  subtotal: number
  shippingFee: number
  totalAmount: number
  cancelReason: string | null
  createdAt: string
  // Backend tính sẵn khách còn được hủy đơn này không.
  canCancel: boolean
  items: OrderItem[]
}

// ----- Trang quản trị -----

export type AdminOrderListItem = {
  id: number
  status: OrderStatus
  receiverName: string
  receiverPhone: string
  totalAmount: number
  createdAt: string
}

export type AdminOrderPage = {
  items: AdminOrderListItem[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type OrderStatusHistory = {
  // null ở dòng đầu tiên, lúc khách đặt hàng.
  fromStatus: OrderStatus | null
  toStatus: OrderStatus
  changedByName: string
  changedAt: string
}

// Giống đơn khách xem, thêm người đặt, vị trí ghim, bước tiếp theo và lịch sử.
export type AdminOrderDetail = OrderDetail & {
  customerName: string
  customerEmail: string | null
  latitude: number | null
  longitude: number | null
  completedAt: string | null
  // null khi đơn đã kết thúc.
  nextStatus: OrderStatus | null
  statusHistories: OrderStatusHistory[]
}

export type AdminProductListItem = {
  id: number
  name: string
  categoryName: string
  unit: string
  imageUrl: string | null
  isHidden: boolean
  variantCount: number
  minPrice: number
  maxPrice: number
  totalStock: number
}

export type AdminProductPage = {
  items: AdminProductListItem[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

export type AdminProductVariant = ProductVariant & {
  isHidden: boolean
  // Gửi lại nguyên giá trị này khi lưu, để backend biết phân loại có vừa bị đổi không.
  rowVersion: string
}

export type AdminProductDetail = {
  id: number
  categoryId: number
  name: string
  description: string | null
  producerName: string
  unit: string
  imageUrl: string | null
  isHidden: boolean
  variants: AdminProductVariant[]
}

export type SaveProductRequest = {
  categoryId: number
  name: string
  description: string
  producerName: string
  unit: string
}

export type SaveVariantRequest = {
  name: string
  price: number
  stockQuantity: number
}

export type DailyRevenue = {
  // Chỉ có ngày, dạng "2026-12-26".
  date: string
  revenue: number
  orderCount: number
}

export type RevenueReport = {
  totalRevenue: number
  orderCount: number
  // Đủ mọi ngày trong khoảng đã chọn, ngày không có đơn thì bằng 0.
  days: DailyRevenue[]
}

export type AccountRole = 'Customer' | 'Staff' | 'Admin'

export type Account = {
  id: number
  fullName: string
  email: string
  role: AccountRole
  status: 'Active' | 'Locked'
  // false là tài khoản tạo bằng Google, đưa lên nhân viên thì phải đặt mật khẩu ban đầu.
  hasPassword: boolean
  createdAt: string
}

// Trang cá nhân của một tài khoản, xem từ trang quản trị.
export type AccountDetail = Account & {
  avatarUrl: string | null
  bio: string | null
}

export type AccountPage = {
  items: Account[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

// Các việc làm được với một tài khoản. Tên trùng với đoạn cuối của địa chỉ API.
export type AccountAction = 'lock' | 'unlock' | 'promote' | 'demote'

export type CreateStaffRequest = {
  fullName: string
  email: string
  password: string
}

// Trùng với enum ActivityAction của backend.
export type ActivityAction =
  | 'Registered'
  | 'LoggedIn'
  | 'StaffCreated'
  | 'AccountLocked'
  | 'AccountUnlocked'
  | 'AccountPromoted'
  | 'AccountDemoted'
  | 'ProfileUpdated'
  | 'AvatarChanged'
  | 'PasswordChanged'
  | 'PasswordSet'
  | 'ProductCreated'
  | 'ProductUpdated'
  | 'ProductHidden'
  | 'ProductShown'
  | 'ProductImageChanged'
  | 'VariantCreated'
  | 'VariantUpdated'
  | 'CategoryCreated'
  | 'CategoryRenamed'
  | 'CategoryDeleted'
  | 'TaskCreated'
  | 'TaskUpdated'
  | 'TaskSubmitted'
  | 'TaskReturned'
  | 'TaskApproved'
  | 'OrderPlaced'
  | 'OrderConfirmed'
  | 'OrderShipping'
  | 'OrderCompleted'
  | 'OrderCancelled'

export type Activity = {
  // Dùng làm key của React, vì dữ liệu lấy từ hai bảng nên mã có thể trùng.
  key: string
  createdAt: string
  userName: string
  userEmail: string
  // Vai trò lúc làm, không phải vai trò hiện tại.
  userRole: AccountRole
  action: ActivityAction
  // Mã đơn hàng, sản phẩm, danh mục, công việc hoặc tài khoản, tùy theo action.
  targetId: number | null
  detail: string | null
}

export type ActivityPage = {
  items: Activity[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

// Overdue do backend tính từ hạn, không ai bấm chọn.
export type WorkTaskState = 'Unseen' | 'Todo' | 'Overdue' | 'InReview' | 'Done'

export type WorkTask = {
  id: number
  title: string
  // Ghi chú ngắn. Nội dung dài nằm trong file giao việc.
  description: string | null
  // Tên file giao việc và file báo cáo, null là chưa có file.
  attachmentName: string | null
  reportName: string | null
  assigneeId: number
  assigneeName: string
  createdByName: string
  // Chỉ có ngày, ví dụ "2026-12-31".
  dueDate: string
  state: WorkTaskState
  // Nằm riêng vì một việc có thể vừa quá hạn vừa chưa xem.
  isUnseen: boolean
  // Lý do của lần trả lại gần nhất. Chỉ người làm và quản trị viên nhận được, người khác thì luôn là null.
  returnReason: string | null
  createdAt: string
}

export type WorkTaskPage = {
  items: WorkTask[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

// Người có thể được giao việc.
export type Assignee = {
  id: number
  fullName: string
  email: string
}

export type SaveWorkTaskRequest = {
  title: string
  description: string
  assigneeId: string
  dueDate: string
  // Lúc sửa mà bỏ trống thì backend giữ file cũ.
  attachment?: File
  removeAttachment: boolean
}

// File của một công việc. Tên trùng với đoạn cuối của địa chỉ API.
export type WorkTaskFileKind = 'attachment' | 'report'

export type User = {
  id: number
  fullName: string
  email: string
  roles: string[]
}

export type LoginResponse = {
  token: string
  expiresAt: string
  user: User
}

export type Profile = {
  fullName: string
  email: string
  avatarUrl: string | null
  bio: string | null
  createdAt: string
  // true là khách khác xem được sản phẩm mình đã mua.
  showPurchases: boolean
  // false là tài khoản tạo bằng Google và chưa đặt mật khẩu.
  hasPassword: boolean
}

// Những gì người khác được thấy ở trang cá nhân của một khách. Ngày có dạng "2026-12-26".
export type PublicProfile = {
  id: number
  fullName: string
  avatarUrl: string | null
  bio: string | null
  joinedOn: string
  // null là chủ trang không cho xem.
  purchases: PurchasedProduct[] | null
}

export type PurchasedProduct = {
  productId: number
  name: string
  imageUrl: string | null
  purchasedOn: string
}

export type SaveProfileRequest = {
  fullName: string
  bio: string
  showPurchases: boolean
}

export type GoogleSettings = {
  // null khi backend chưa cài Client ID.
  clientId: string | null
}
