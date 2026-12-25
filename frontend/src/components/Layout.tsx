import { useEffect } from 'react'
import { Outlet, ScrollRestoration } from 'react-router'
import { useAuthStore } from '../authStore.ts'
import Footer from './Footer.tsx'
import Header from './Header.tsx'

// Khung chung của mọi trang. Outlet là chỗ trang con hiện ra.
export default function Layout() {
  const session = useAuthStore((state) => state.session)
  const logout = useAuthStore((state) => state.logout)

  // Tự đăng xuất khi vé hết hạn. Mở lại trang lúc vé đã hết hạn thì thời gian chờ là số âm,
  // trình duyệt chạy logout ngay.
  useEffect(() => {
    if (!session) return
    const timer = setTimeout(logout, new Date(session.expiresAt).getTime() - Date.now())
    return () => clearTimeout(timer)
  }, [session, logout])

  return (
    <div className="flex min-h-screen flex-col">
      <Header />
      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-6">
        <Outlet />
      </main>
      <Footer />
      {/* Sang trang mới thì về đầu trang, bấm Quay lại thì về đúng chỗ cũ. */}
      <ScrollRestoration />
    </div>
  )
}
