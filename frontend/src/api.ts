import { useAuthStore } from './authStore.ts'
import type {
  Category,
  CreatedOrder,
  CreateOrderRequest,
  LoginResponse,
  ProductDetail,
  ProductPage,
  User,
} from './types.ts'

// Lỗi có kèm mã HTTP, để trang biết là lỗi gì. Ví dụ 409 là email đã được đăng ký.
export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

// Mọi lời gọi API đi qua đây, để cách báo lỗi giống nhau ở mọi trang.
async function sendRequest(url: string, defaultMessage: string, options?: RequestInit) {
  // getState đọc kho ở ngoài component, nơi không gọi được useAuthStore như một hook.
  const { session, logout } = useAuthStore.getState()
  const headers = new Headers(options?.headers)
  // Vé đăng nhập đi kèm trong header, backend đọc vé để biết ai đang gọi.
  if (session) headers.set('Authorization', `Bearer ${session.token}`)

  const response = await fetch(url, { ...options, headers }).catch(() => {
    // fetch chỉ báo lỗi kiểu này khi không nối được tới máy chủ, nên không có mã HTTP.
    throw new ApiError(0, 'Không kết nối được tới máy chủ. Vui lòng thử lại sau.')
  })

  // Đang đăng nhập mà vẫn bị 401 nghĩa là vé hết hạn hoặc không còn hợp lệ.
  if (response.status === 401 && session) {
    logout()
    throw new ApiError(401, 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.')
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

  return response.json()
}

function getJson(url: string) {
  return sendRequest(url, 'Không tải được dữ liệu. Vui lòng thử lại sau.')
}

function postJson(url: string, body: object) {
  return sendRequest(url, 'Không gửi được thông tin. Vui lòng thử lại sau.', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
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

export function createOrder(request: CreateOrderRequest): Promise<CreatedOrder> {
  return postJson('/api/orders', request)
}
