import { Outlet, ScrollRestoration } from 'react-router'
import { useAutoLogout } from '../useAutoLogout.ts'
import CustomerViewBar from './CustomerViewBar.tsx'
import Footer from './Footer.tsx'
import Header from './Header.tsx'

// Khung chung của mọi trang. Outlet là chỗ trang con hiện ra.
export default function Layout() {
  useAutoLogout()

  return (
    <div className="flex min-h-screen flex-col">
      <Header />
      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-6">
        <Outlet />
      </main>
      <Footer />
      <CustomerViewBar />
      {/* Sang trang mới thì về đầu trang, bấm Quay lại thì về đúng chỗ cũ. */}
      <ScrollRestoration />
    </div>
  )
}
