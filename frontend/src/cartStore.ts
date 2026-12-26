import { useQueries } from '@tanstack/react-query'
import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import { ApiError, getProduct } from './api.ts'
import { useAuthStore } from './authStore.ts'
import type { LoginResponse } from './types.ts'

// Chỉ lưu mã và số lượng. Tên, giá, tồn kho luôn lấy mới từ API, vì có thể đổi sau khi khách bỏ vào giỏ.
export type CartItem = {
  productId: number
  variantId: number
  quantity: number
}

type CartState = {
  // Mỗi tài khoản một giỏ, tìm theo mã tài khoản. Chưa đăng nhập thì dùng giỏ "guest".
  carts: Record<string, CartItem[]>
  addItem: (item: CartItem) => void
  setQuantity: (variantId: number, quantity: number) => void
  removeItem: (variantId: number) => void
  clear: () => void
  moveGuestCart: () => void
}

const guestKey = 'guest'

function getCartKey(session: LoginResponse | null) {
  return session ? String(session.user.id) : guestKey
}

// Đổi giỏ của người đang dùng web, giỏ của các tài khoản khác giữ nguyên.
function changeCurrentCart(state: CartState, change: (items: CartItem[]) => CartItem[]) {
  const key = getCartKey(useAuthStore.getState().session)
  return { carts: { ...state.carts, [key]: change(state.carts[key] ?? []) } }
}

// Phân loại đã có trong giỏ thì cộng số lượng, không thêm dòng mới.
function addToItems(items: CartItem[], newItem: CartItem) {
  const isInCart = items.some((item) => item.variantId === newItem.variantId)
  if (!isInCart) return [...items, newItem]
  return items.map((item) =>
    item.variantId === newItem.variantId ? { ...item, quantity: item.quantity + newItem.quantity } : item,
  )
}

// Kho giỏ hàng, chép vào localStorage với tên "carts" nên tải lại trang vẫn còn.
export const useCartStore = create<CartState>()(
  persist(
    (set) => ({
      carts: {},
      addItem: (newItem) => set((state) => changeCurrentCart(state, (items) => addToItems(items, newItem))),
      setQuantity: (variantId, quantity) =>
        set((state) =>
          changeCurrentCart(state, (items) =>
            items.map((item) => (item.variantId === variantId ? { ...item, quantity } : item)),
          ),
        ),
      removeItem: (variantId) =>
        set((state) => changeCurrentCart(state, (items) => items.filter((item) => item.variantId !== variantId))),
      clear: () => set((state) => changeCurrentCart(state, () => [])),
      // Gộp món đã chọn lúc chưa đăng nhập vào giỏ của tài khoản, rồi làm trống giỏ "guest".
      moveGuestCart: () =>
        set((state) => {
          const guestItems = state.carts[guestKey] ?? []
          const { carts } = changeCurrentCart(state, (items) => guestItems.reduce(addToItems, items))
          return { carts: { ...carts, [guestKey]: [] } }
        }),
    }),
    { name: 'carts' },
  ),
)

// Khách vừa đăng nhập, từ trang đăng nhập hay đăng ký đều vậy, thì mang theo món đã chọn trước đó.
// Nhân viên không mua hàng nên không nhận giỏ này.
useAuthStore.subscribe((state, previous) => {
  if (!previous.session && state.session?.user.roles.includes('Customer')) {
    useCartStore.getState().moveGuestCart()
  }
})

// Để ở ngoài hàm, vì mỗi lần trả về một mảng mới thì React tưởng giỏ vừa đổi.
const emptyCart: CartItem[] = []

// Các món trong giỏ của người đang dùng web.
export function useCartItems() {
  const key = useAuthStore((state) => getCartKey(state.session))
  return useCartStore((state) => state.carts[key] ?? emptyCart)
}

// Ghép giỏ hàng với thông tin sản phẩm mới nhất. Trang giỏ hàng và trang đặt hàng cùng dùng.
export function useCartLines() {
  const items = useCartItems()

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
