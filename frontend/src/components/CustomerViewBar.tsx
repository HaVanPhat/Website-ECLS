import { useAuthStore } from '../authStore.ts'

// Dải báo dính ở đáy màn hình khi quản trị viên đang xem như khách hàng.
// Đặt ở đáy để header giữ nguyên vị trí, giống hệt cái khách thấy.
export default function CustomerViewBar() {
  const isCustomerView = useAuthStore((state) => state.isCustomerView)
  const setCustomerView = useAuthStore((state) => state.setCustomerView)

  if (!isCustomerView) return null

  return (
    <div role="status" className="sticky bottom-0 z-10 border-t-4 border-brand bg-white">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-4 py-3">
        <p>
          <strong>Đang xem như khách hàng.</strong> Muốn thử đặt hàng, xem đơn và sổ địa chỉ thì đăng nhập bằng tài
          khoản khách.
        </p>
        <button
          type="button"
          onClick={() => setCustomerView(false)}
          className="shrink-0 cursor-pointer rounded-md bg-brand px-4 py-2 text-white hover:bg-brand-dark"
        >
          Thoát xem thử
        </button>
      </div>
    </div>
  )
}
