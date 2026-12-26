import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import type { LoginResponse } from './types.ts'

type AuthState = {
  // null nghĩa là chưa đăng nhập.
  session: LoginResponse | null
  // Quản trị viên đang xem web như khách hàng. Chỉ đổi giao diện, quyền ở backend vẫn như cũ.
  isCustomerView: boolean
  login: (session: LoginResponse) => void
  logout: () => void
  setCustomerView: (isCustomerView: boolean) => void
}

// Kho giữ trạng thái đăng nhập, trang nào cũng đọc được.
// persist chép kho vào localStorage với tên "auth", nhờ vậy tải lại trang vẫn còn đăng nhập.
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      session: null,
      isCustomerView: false,
      login: (session) => set({ session, isCustomerView: false }),
      logout: () => set({ session: null, isCustomerView: false }),
      setCustomerView: (isCustomerView) => set({ isCustomerView }),
    }),
    { name: 'auth' },
  ),
)

// Có hiện giao diện nhân viên không: ẩn giỏ hàng, hiện phần quản trị.
// Quản trị viên đang xem như khách hàng thì coi như không phải nhân viên.
export function useIsStaff() {
  return useAuthStore((state) => !state.isCustomerView && (state.session?.user.roles.includes('Staff') ?? false))
}
