import type { Category, ProductDetail, ProductPage } from './types.ts'

// Mọi lời gọi API đi qua đây, để cách báo lỗi giống nhau ở mọi trang.
async function getJson(url: string) {
  const response = await fetch(url)

  if (!response.ok) {
    // Backend gửi câu báo lỗi trong "detail". Khi backend chưa chạy thì không có nội dung này.
    const problem = await response.json().catch(() => null)
    const defaultMessage =
      response.status === 404
        ? 'Không tìm thấy nội dung này.'
        : 'Không tải được dữ liệu. Vui lòng thử lại sau.'
    throw new Error(problem?.detail ?? defaultMessage)
  }

  return response.json()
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
