import { Link, Navigate, NavLink, Outlet, ScrollRestoration, useLocation } from 'react-router'
import { useAuthStore } from '../../authStore.ts'
import { useAutoLogout } from '../../useAutoLogout.ts'

const menu = [
  { to: '/admin/orders', label: 'Đơn hàng' },
  { to: '/admin/products', label: 'Sản phẩm' },
  { to: '/admin/categories', label: 'Danh mục' },
]

// Khung chung của các trang quản trị. Chặn ở đây chỉ để giao diện gọn,
// backend vẫn tự kiểm tra vai trò ở mỗi API.
export default function AdminLayout() {
  useAutoLogout()
  const session = useAuthStore((state) => state.session)
  const logout = useAuthStore((state) => state.logout)
  const location = useLocation()

  if (!session) {
    return <Navigate to="/login" state={{ from: location.pathname + location.search }} replace />
  }

  if (!session.user.roles.includes('Staff')) {
    return (
      <main className="mx-auto max-w-6xl px-4 py-6">
        <title>Không có quyền | ECLS</title>
        <h1 className="mb-4 text-2xl font-bold">Trang này chỉ dành cho nhân viên</h1>
        <Link to="/" className="text-brand-dark underline">
          Về trang sản phẩm
        </Link>
      </main>
    )
  }

  return (
    <div className="min-h-screen">
      <header className="bg-white shadow-sm">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-4 gap-y-2 px-4 py-3">
          <Link to="/admin">
            <img src="/logo-ngang.svg" alt="ECLS, về trang quản trị" className="h-10" />
          </Link>
          <p className="font-semibold">Quản trị</p>
          <div className="ml-auto flex items-center gap-4">
            <span title={session.user.fullName} className="hidden max-w-40 truncate md:inline">
              {session.user.fullName}
            </span>
            <Link to="/" className="text-brand-dark underline">
              Xem trang bán hàng
            </Link>
            <button
              type="button"
              onClick={logout}
              className="cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand"
            >
              Đăng xuất
            </button>
          </div>
        </div>
        <nav aria-label="Menu quản trị" className="bg-brand">
          <div className="mx-auto flex max-w-6xl overflow-x-auto px-4">
            {/* NavLink tự biết mình có đang là trang hiện tại không. */}
            {menu.map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                className={({ isActive }) =>
                  `px-4 py-3 whitespace-nowrap text-white hover:bg-brand-dark ${isActive ? 'bg-brand-dark font-semibold' : ''}`
                }
              >
                {item.label}
              </NavLink>
            ))}
          </div>
        </nav>
      </header>
      <main className="mx-auto max-w-6xl px-4 py-6">
        <Outlet />
      </main>
      <footer className="px-4 py-6 text-center text-sm text-gray-600">Bản demo, không nhận đơn thật</footer>
      <ScrollRestoration />
    </div>
  )
}
