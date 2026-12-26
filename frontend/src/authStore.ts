import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { LoginResponse } from './types.ts'

type AuthState = {
  // null nghĩa là chưa đăng nhập.
  session: LoginResponse | null
  login: (session: LoginResponse) => void
  logout: () => void
  setFullName: (fullName: string) => void
}

// Kho giữ trạng thái đăng nhập, trang nào cũng đọc được.
// persist chép kho vào localStorage với tên "auth", nhờ vậy tải lại trang vẫn còn đăng nhập.
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      session: null,
      login: (session) => set({ session }),
      logout: () => set({ session: null }),
      // Chỉ thay họ tên, giữ nguyên vé. Header đọc tên từ kho này nên đổi theo ngay.
      setFullName: (fullName) =>
        set(({ session }) => ({ session: session && { ...session, user: { ...session.user, fullName } } })),
    }),
    { name: 'auth' },
  ),
)

// Trình duyệt báo "storage" khi một tab khác vừa sửa localStorage. Đọc lại kho để tab này có vé và họ tên mới,
// nếu không thì đổi mật khẩu ở tab kia xong, tab này vẫn dùng vé cũ và bị thoát.
// Tab chưa đăng nhập thì bỏ qua, để không gộp giỏ hàng của khách hai lần.
window.addEventListener('storage', (event) => {
  if (event.key === 'auth' && useAuthStore.getState().session) void useAuthStore.persist.rehydrate()
})

// Nhân viên và quản trị viên không mua hàng, nên giao diện ẩn phần giỏ hàng với họ.
export function useIsStaff() {
  return useAuthStore((state) => state.session?.user.roles.includes('Staff') ?? false)
}

// Quản trị viên có thêm trang doanh thu và các nút thay đổi tài khoản.
export function useIsAdmin() {
  return useAuthStore((state) => state.session?.user.roles.includes('Admin') ?? false)
}
