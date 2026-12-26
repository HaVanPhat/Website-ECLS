import { useAuthStore } from './authStore.ts'
import type {
  Account,
  AccountAction,
  AccountDetail,
  AccountPage,
  ActivityPage,
  Address,
  AdminOrderDetail,
  AdminOrderPage,
  AdminProductDetail,
  AdminProductPage,
  Assignee,
  Category,
  CreateOrderRequest,
  CreateStaffRequest,
  GoogleSettings,
  LoginResponse,
  MapLocation,
  OrderDetail,
  OrderPage,
  OrderStatus,
  ProductDetail,
  ProductPage,
  Profile,
  PublicProfile,
  RevenueReport,
  SaveAddressRequest,
  SaveProductRequest,
  SaveProfileRequest,
  SaveVariantRequest,
  SaveWorkTaskRequest,
  User,
  WorkTaskFileKind,
  WorkTaskPage,
} from './types.ts'

// Lỗi có kèm mã HTTP, để trang biết là lỗi gì. Ví dụ 409 là email đã được đăng ký.
export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

// Lỗi do API chưa chạy hoặc mất kết nối, thường tự hết sau một lúc.
// 0 là không nối được. 502, 503, 504 là Vite (hoặc máy chủ trung gian) không gọi được API.
export function isServerUnreachable(error: Error | null) {
  return error instanceof ApiError && [0, 502, 503, 504].includes(error.status)
}

// Mọi lời gọi API đi qua đây, để cách báo lỗi giống nhau ở mọi trang. Trả về nguyên response, chưa đọc nội dung.
async function fetchApi(url: string, defaultMessage: string, options?: RequestInit) {
  // getState đọc kho ở ngoài component, nơi không gọi được useAuthStore như một hook.
  const { session, logout } = useAuthStore.getState()
  const headers = new Headers(options?.headers)
  // Vé đăng nhập đi kèm trong header, backend đọc vé để biết ai đang gọi.
  if (session) headers.set('Authorization', `Bearer ${session.token}`)

  const response = await fetch(url, { ...options, headers }).catch(() => {
    // fetch chỉ báo lỗi kiểu này khi không nối được tới máy chủ, nên không có mã HTTP.
    throw new ApiError(0, 'Không kết nối được tới máy chủ. Vui lòng thử lại sau.')
  })

  if ([502, 503, 504].includes(response.status)) {
    throw new ApiError(response.status, 'Không kết nối được tới máy chủ. Vui lòng thử lại sau.')
  }

  // Đang đăng nhập mà vẫn bị 401 nghĩa là vé hết hạn hoặc không còn hợp lệ.
  if (response.status === 401 && session) {
    // Vừa đổi mật khẩu xong thì kho đã có vé mới. Lời gọi cũ về trễ không được xóa vé mới đó.
    if (useAuthStore.getState().session?.token === session.token) logout()
    throw new ApiError(401, 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.')
  }

  // Ví dụ nhân viên mở trang đơn hàng của khách.
  if (response.status === 403) {
    throw new ApiError(403, 'Tài khoản này không dùng được chức năng này.')
  }

  if (!response.ok) {
    // Backend gửi câu báo lỗi trong "detail". Khi backend chưa chạy thì không có nội dung này.
    const problem = await response.json().catch(() => null)
    // Lỗi kiểm tra dữ liệu (400) thì các câu báo nằm trong "errors", xếp theo từng ô. Lấy câu đầu tiên.
    const validationMessage = Object.values<string[]>(problem?.errors ?? {}).flat()[0]
    throw new ApiError(
      response.status,
      problem?.detail ?? validationMessage ?? (response.status === 404 ? 'Không tìm thấy nội dung này.' : defaultMessage),
    )
  }

  return response
}

async function sendRequest(url: string, defaultMessage: string, options?: RequestInit) {
  const response = await fetchApi(url, defaultMessage, options)

  // 204 nghĩa là đã làm xong và không có nội dung trả về, ví dụ khi hủy đơn.
  if (response.status === 204) return null

  return response.json()
}

function getJson(url: string) {
  return sendRequest(url, 'Không tải được dữ liệu. Vui lòng thử lại sau.')
}

function sendJson(method: 'POST' | 'PUT', url: string, body: object) {
  return sendRequest(url, 'Không gửi được thông tin. Vui lòng thử lại sau.', {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
}

// FormData gửi được file. Không tự đặt Content-Type, trình duyệt lo phần đó.
function sendForm(method: 'POST' | 'PUT', url: string, body: FormData) {
  return sendRequest(url, 'Không gửi được thông tin. Vui lòng thử lại sau.', { method, body })
}

function postJson(url: string, body: object) {
  return sendJson('POST', url, body)
}

export function getCategories(): Promise<Category[]> {
  return getJson('/api/categories')
}

export function getProducts(categoryId: string, search: string, page: number): Promise<ProductPage> {
  // URLSearchParams tự mã hóa dấu tiếng Việt và ký tự đặc biệt trong từ khóa.
  const params = new URLSearchParams({ page: String(page) })
  if (categoryId) params.set('categoryId', categoryId)
  if (search) params.set('search', search)

  return getJson(`/api/products?${params}`)
}

export function getProduct(id: string): Promise<ProductDetail> {
  return getJson(`/api/products/${encodeURIComponent(id)}`)
}

export function register(fullName: string, email: string, password: string): Promise<User> {
  return postJson('/api/auth/register', { fullName, email, password })
}

export function login(email: string, password: string): Promise<LoginResponse> {
  return postJson('/api/auth/login', { email, password })
}

export function getGoogleSettings(): Promise<GoogleSettings> {
  return getJson('/api/auth/google')
}

// password chỉ cần khi email Google trùng một tài khoản đã có.
export function loginWithGoogle(idToken: string, password?: string): Promise<LoginResponse> {
  return postJson('/api/auth/google', { idToken, password })
}

export function getProfile(): Promise<Profile> {
  return getJson('/api/profile')
}

export function updateProfile(request: SaveProfileRequest): Promise<null> {
  return sendJson('PUT', '/api/profile', request)
}

// Trang cá nhân của một khách, phần người khác được thấy.
export function getPublicProfile(id: string): Promise<PublicProfile> {
  return getJson(`/api/users/${encodeURIComponent(id)}`)
}

export function updateAvatar(file: File): Promise<null> {
  const body = new FormData()
  body.append('file', file)

  return sendRequest('/api/profile/avatar', 'Không tải được ảnh lên. Vui lòng thử lại sau.', { method: 'PUT', body })
}

export function removeAvatar(): Promise<null> {
  return sendRequest('/api/profile/avatar', 'Không gỡ được ảnh. Vui lòng thử lại sau.', { method: 'DELETE' })
}

// Trả vé mới, vì đổi mật khẩu xong thì mọi vé cũ hết dùng được. Tài khoản chưa có mật khẩu thì bỏ trống currentPassword.
export function changePassword(newPassword: string, currentPassword?: string): Promise<LoginResponse> {
  return sendJson('PUT', '/api/profile/password', { currentPassword, newPassword })
}

export function createOrder(request: CreateOrderRequest): Promise<OrderDetail> {
  return postJson('/api/orders', request)
}

export function getOrders(page: number): Promise<OrderPage> {
  return getJson(`/api/orders?page=${page}`)
}

export function getOrder(id: string): Promise<OrderDetail> {
  return getJson(`/api/orders/${encodeURIComponent(id)}`)
}

export function cancelOrder(id: number, reason: string): Promise<null> {
  return postJson(`/api/orders/${id}/cancel`, { reason })
}

export function getAddresses(): Promise<Address[]> {
  return getJson('/api/addresses')
}

export function createAddress(request: SaveAddressRequest): Promise<null> {
  return postJson('/api/addresses', request)
}

export function updateAddress(id: number, request: SaveAddressRequest): Promise<null> {
  return sendJson('PUT', `/api/addresses/${id}`, request)
}

export function setDefaultAddress(id: number): Promise<null> {
  return sendRequest(`/api/addresses/${id}/default`, 'Không đổi được địa chỉ mặc định.', { method: 'PUT' })
}

// address là null khi không tìm được địa chỉ ở vị trí đó.
export function getAddressAt({ latitude, longitude }: MapLocation): Promise<{ address: string | null }> {
  return getJson(`/api/geocoding/reverse?latitude=${latitude}&longitude=${longitude}`)
}

// location là null khi không tìm được địa chỉ này trên bản đồ.
export function findLocation(address: string): Promise<{ location: MapLocation | null }> {
  return getJson(`/api/geocoding/search?${new URLSearchParams({ address })}`)
}

export function deleteAddress(id: number): Promise<null> {
  return sendRequest(`/api/addresses/${id}`, 'Không xóa được địa chỉ.', { method: 'DELETE' })
}

// ----- Trang quản trị: backend chỉ cho nhân viên và quản trị viên gọi -----

export function getAdminOrders(status: string, search: string, page: number): Promise<AdminOrderPage> {
  const params = new URLSearchParams({ page: String(page), pageSize: '20' })
  if (status) params.set('status', status)
  if (search) params.set('search', search)

  return getJson(`/api/admin/orders?${params}`)
}

export function getAdminOrder(id: string): Promise<AdminOrderDetail> {
  return getJson(`/api/admin/orders/${encodeURIComponent(id)}`)
}

export function updateOrderStatus(id: number, status: OrderStatus): Promise<null> {
  return sendJson('PUT', `/api/admin/orders/${id}/status`, { status })
}

export function cancelOrderByStaff(id: number, reason: string): Promise<null> {
  return postJson(`/api/admin/orders/${id}/cancel`, { reason })
}

export function createCategory(name: string): Promise<Category> {
  return postJson('/api/categories', { name })
}

export function updateCategory(id: number, name: string): Promise<null> {
  return sendJson('PUT', `/api/categories/${id}`, { name })
}

export function deleteCategory(id: number): Promise<null> {
  return sendRequest(`/api/categories/${id}`, 'Không xóa được danh mục.', { method: 'DELETE' })
}

export function getAdminProducts(categoryId: string, search: string, page: number): Promise<AdminProductPage> {
  const params = new URLSearchParams({ page: String(page), pageSize: '20' })
  if (categoryId) params.set('categoryId', categoryId)
  if (search) params.set('search', search)

  return getJson(`/api/admin/products?${params}`)
}

export function getAdminProduct(id: string): Promise<AdminProductDetail> {
  return getJson(`/api/admin/products/${encodeURIComponent(id)}`)
}

export function createProduct(
  request: SaveProductRequest & { variants: SaveVariantRequest[] },
): Promise<AdminProductDetail> {
  return postJson('/api/admin/products', request)
}

export function updateProduct(id: number, request: SaveProductRequest & { isHidden: boolean }): Promise<null> {
  return sendJson('PUT', `/api/admin/products/${id}`, request)
}

export function addVariant(productId: number, request: SaveVariantRequest): Promise<null> {
  return postJson(`/api/admin/products/${productId}/variants`, request)
}

export function updateVariant(
  productId: number,
  variantId: number,
  request: SaveVariantRequest & { isHidden: boolean; rowVersion: string },
): Promise<null> {
  return sendJson('PUT', `/api/admin/products/${productId}/variants/${variantId}`, request)
}

export function updateProductImage(id: number, file: File): Promise<null> {
  // FormData gửi được file. Không tự đặt Content-Type, trình duyệt lo phần đó.
  const body = new FormData()
  body.append('file', file)

  return sendRequest(`/api/admin/products/${id}/image`, 'Không tải được ảnh lên. Vui lòng thử lại sau.', {
    method: 'PUT',
    body,
  })
}

// ----- Doanh thu, lịch sử, tài khoản -----

// Chỉ quản trị viên gọi được.
export function getRevenue(from: string, to: string): Promise<RevenueReport> {
  return getJson(`/api/admin/revenue?${new URLSearchParams({ from, to })}`)
}

type ActivityFilter = {
  from: string
  to: string
  role: string
  action: string
  search: string
}

export function getActivities(filter: ActivityFilter, page: number): Promise<ActivityPage> {
  const params = new URLSearchParams({ from: filter.from, to: filter.to, page: String(page) })
  if (filter.role) params.set('role', filter.role)
  if (filter.action) params.set('action', filter.action)
  if (filter.search) params.set('search', filter.search)

  return getJson(`/api/admin/activities?${params}`)
}

export function getAccounts(role: string, status: string, search: string, page: number): Promise<AccountPage> {
  const params = new URLSearchParams({ page: String(page) })
  if (role) params.set('role', role)
  if (status) params.set('status', status)
  if (search) params.set('search', search)

  return getJson(`/api/admin/accounts?${params}`)
}

export function getAccount(id: string): Promise<AccountDetail> {
  return getJson(`/api/admin/accounts/${encodeURIComponent(id)}`)
}

// Các lời gọi làm thay đổi tài khoản chỉ dành cho quản trị viên.
export function createStaff(request: CreateStaffRequest): Promise<Account> {
  return postJson('/api/admin/accounts', request)
}

// password chỉ cần khi đưa lên nhân viên một tài khoản chưa có mật khẩu.
export function changeAccount(id: number, action: AccountAction, password?: string): Promise<null> {
  return postJson(`/api/admin/accounts/${id}/${action}`, { password })
}

// ----- Công việc -----

// assigneeId để trống là việc của mọi người.
export function getWorkTasks(assigneeId: string, state: string, page: number): Promise<WorkTaskPage> {
  const params = new URLSearchParams({ page: String(page) })
  if (assigneeId) params.set('assigneeId', assigneeId)
  if (state) params.set('state', state)

  return getJson(`/api/admin/tasks?${params}`)
}

// Tải nội dung file của công việc. Không dùng được thẻ <a> thông thường,
// vì khi bấm vào link trình duyệt không gửi kèm vé đăng nhập.
export async function getWorkTaskFile(id: number, kind: WorkTaskFileKind): Promise<Blob> {
  const response = await fetchApi(`/api/admin/tasks/${id}/${kind}`, 'Không tải được file. Vui lòng thử lại sau.')
  return response.blob()
}

// Số việc chưa xem của người đang đăng nhập.
export function getUnseenTaskCount(): Promise<number> {
  return getJson('/api/admin/tasks/unseen-count')
}

// Người làm tự đánh dấu việc của mình là đã xem hoặc chưa xem.
export function setWorkTaskSeen(id: number, isSeen: boolean): Promise<null> {
  return postJson(`/api/admin/tasks/${id}/${isSeen ? 'seen' : 'unseen'}`, {})
}

// Người làm báo đã làm xong, chờ quản trị viên duyệt. File báo cáo không bắt buộc.
export function submitWorkTask(id: number, report?: File): Promise<null> {
  const body = new FormData()
  if (report) body.append('report', report)

  return sendForm('POST', `/api/admin/tasks/${id}/submit`, body)
}

// Các lời gọi còn lại chỉ dành cho quản trị viên.
export function getAssignees(): Promise<Assignee[]> {
  return getJson('/api/admin/tasks/assignees')
}

export function createWorkTask(request: SaveWorkTaskRequest): Promise<null> {
  return sendForm('POST', '/api/admin/tasks', toWorkTaskForm(request))
}

export function updateWorkTask(id: number, request: SaveWorkTaskRequest): Promise<null> {
  return sendForm('PUT', `/api/admin/tasks/${id}`, toWorkTaskForm(request))
}

function toWorkTaskForm(request: SaveWorkTaskRequest) {
  const body = new FormData()
  body.append('title', request.title)
  body.append('description', request.description)
  body.append('assigneeId', request.assigneeId)
  body.append('dueDate', request.dueDate)
  body.append('removeAttachment', String(request.removeAttachment))
  if (request.attachment) body.append('attachment', request.attachment)
  return body
}

export function approveWorkTask(id: number): Promise<null> {
  return postJson(`/api/admin/tasks/${id}/approve`, {})
}

export function returnWorkTask(id: number, reason: string): Promise<null> {
  return postJson(`/api/admin/tasks/${id}/return`, { reason })
}
