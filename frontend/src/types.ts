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
