import type { OrderItemSummary } from './types.ts'

// 50000 thành "50.000 đ".
export function formatPrice(price: number) {
  return `${price.toLocaleString('vi-VN')} đ`
}

export function formatPriceRange(minPrice: number, maxPrice: number) {
  if (minPrice === maxPrice) return formatPrice(minPrice)
  return `${formatPrice(minPrice)} - ${formatPrice(maxPrice)}`
}

// Ví dụ "2 gói Chè xanh, 100g". Sản phẩm không chia loại thì bỏ chữ "Mặc định" cho gọn.
export function formatOrderItem(item: OrderItemSummary) {
  const name = `${item.quantity} ${item.unit} ${item.productName}`
  return item.variantName === 'Mặc định' ? name : `${name}, ${item.variantName}`
}

// Backend gửi giờ UTC, trình duyệt tự đổi sang giờ trên máy khách. Ví dụ "14:30 25/12/2026".
export function formatDateTime(value: string) {
  return new Date(value).toLocaleString('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  })
}

// Giống formatDateTime nhưng bỏ giờ. Ví dụ "25/12/2026".
export function formatDateOnly(value: string) {
  return new Date(value).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' })
}

// "2026-12-26" thành "26/12/2026". Tách chữ chứ không dùng Date, để không bị lệch ngày do múi giờ.
export function formatDate(value: string) {
  return value.split('-').reverse().join('/')
}
