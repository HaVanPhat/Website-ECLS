import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { LoginResponse } from './types.ts'

type AuthState = {
  // null nghĩa là chưa đăng nhập.
  session: LoginResponse | null
  login: (session: LoginResponse) => void
  logout: () => void
}

// Kho giữ trạng thái đăng nhập, trang nào cũng đọc được.
// persist chép kho vào localStorage với tên "auth", nhờ vậy tải lại trang vẫn còn đăng nhập.
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      session: null,
      login: (session) => set({ session }),
      logout: () => set({ session: null }),
    }),
    { name: 'auth' },
  ),
)

// Nhân viên và quản trị viên không mua hàng, nên giao diện ẩn phần giỏ hàng với họ.
export function useIsStaff() {
  return useAuthStore((state) => state.session?.user.roles.includes('Staff') ?? false)
}

// Quản trị viên có thêm trang doanh thu và các nút thay đổi tài khoản.
export function useIsAdmin() {
  return useAuthStore((state) => state.session?.user.roles.includes('Admin') ?? false)
}
