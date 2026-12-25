import { useQueries } from '@tanstack/react-query'
import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import { ApiError, getProduct } from './api.ts'

// Chỉ lưu mã và số lượng. Tên, giá, tồn kho luôn lấy mới từ API, vì có thể đổi sau khi khách bỏ vào giỏ.
export type CartItem = {
  productId: number
  variantId: number
  quantity: number
}

type CartState = {
  items: CartItem[]
  addItem: (item: CartItem) => void
  setQuantity: (variantId: number, quantity: number) => void
  removeItem: (variantId: number) => void
  clear: () => void
}

// Kho giỏ hàng, chép vào localStorage với tên "cart" nên tải lại trang vẫn còn.
export const useCartStore = create<CartState>()(
  persist(
    (set) => ({
      items: [],
      addItem: (newItem) =>
        set((state) => {
          // Phân loại đã có trong giỏ thì cộng số lượng, không thêm dòng mới.
          const isInCart = state.items.some((item) => item.variantId === newItem.variantId)
          if (!isInCart) return { items: [...state.items, newItem] }
          return {
            items: state.items.map((item) =>
              item.variantId === newItem.variantId
                ? { ...item, quantity: item.quantity + newItem.quantity }
                : item,
            ),
          }
        }),
      setQuantity: (variantId, quantity) =>
        set((state) => ({
          items: state.items.map((item) => (item.variantId === variantId ? { ...item, quantity } : item)),
        })),
      removeItem: (variantId) =>
        set((state) => ({ items: state.items.filter((item) => item.variantId !== variantId) })),
      clear: () => set({ items: [] }),
    }),
    { name: 'cart' },
  ),
)

// Ghép giỏ hàng với thông tin sản phẩm mới nhất. Trang giỏ hàng và trang đặt hàng cùng dùng.
export function useCartLines() {
  const items = useCartStore((state) => state.items)

  // Hai phân loại của cùng một sản phẩm thì chỉ cần tải sản phẩm đó một lần.
  const productIds = [...new Set(items.map((item) => item.productId))]
  const productQueries = useQueries({
    queries: productIds.map((id) => ({
      // Cùng queryKey với trang chi tiết, để dùng chung dữ liệu đã tải.
      queryKey: ['product', String(id)],
      queryFn: () => getProduct(String(id)),
    })),
  })

  const lines = items.map((item) => {
    const query = productQueries[productIds.indexOf(item.productId)]
    const product = query.data
    const variant = product?.variants.find((v) => v.id === item.variantId)

    // problem là lý do chưa mua được dòng này, null là mua được.
    let problem: string | null = null
    if (isNotFound(query.error) || (product && !variant)) problem = 'Sản phẩm đã ngừng bán.'
    else if (variant && variant.stockQuantity === 0) problem = 'Hết hàng.'
    else if (variant && variant.stockQuantity < item.quantity) problem = `Chỉ còn ${variant.stockQuantity}.`

    return { ...item, product, variant, problem }
  })

  return {
    lines,
    isPending: productQueries.some((query) => query.isPending),
    // Lỗi 404 đã báo riêng ở từng dòng, đây là lỗi khác, ví dụ mất kết nối.
    error: productQueries.find((query) => query.error && !isNotFound(query.error))?.error,
    hasProblem: lines.some((line) => line.problem),
    // Chỉ để khách xem trước. Tổng tiền thật do backend tính khi đặt hàng.
    total: lines.reduce((sum, line) => sum + (line.variant?.price ?? 0) * line.quantity, 0),
  }
}

function isNotFound(error: Error | null) {
  return error instanceof ApiError && error.status === 404
}
