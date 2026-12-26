import { useEffect } from 'react'
import { useAuthStore } from './authStore.ts'

// Tự đăng xuất khi vé hết hạn, dùng chung cho trang bán hàng và trang quản trị.
export function useAutoLogout() {
  const session = useAuthStore((state) => state.session)
  const logout = useAuthStore((state) => state.logout)

  // Mở lại trang lúc vé đã hết hạn thì thời gian chờ là số âm, trình duyệt chạy logout ngay.
  useEffect(() => {
    if (!session) return
    const timer = setTimeout(logout, new Date(session.expiresAt).getTime() - Date.now())
    return () => clearTimeout(timer)
  }, [session, logout])
}
