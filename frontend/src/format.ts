// 50000 thành "50.000 đ".
export function formatPrice(price: number) {
  return `${price.toLocaleString('vi-VN')} đ`
}

export function formatPriceRange(minPrice: number, maxPrice: number) {
  if (minPrice === maxPrice) return formatPrice(minPrice)
  return `${formatPrice(minPrice)} - ${formatPrice(maxPrice)}`
}
