// 50000 thành "50.000 đ".
export function formatPrice(price: number) {
  return `${price.toLocaleString('vi-VN')} đ`
}

export function formatPriceRange(minPrice: number, maxPrice: number) {
  if (minPrice === maxPrice) return formatPrice(minPrice)
  return `${formatPrice(minPrice)} - ${formatPrice(maxPrice)}`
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
