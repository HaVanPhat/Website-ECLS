import { NavLink, useLocation } from 'react-router'
import { useIsAdmin, useIsStaff } from '../authStore.ts'

const shopMenu = [
  { to: '/', label: 'Sản phẩm' },
  { to: '/about', label: 'Giới thiệu' },
]

const adminMenu = [
  { to: '/admin/orders', label: 'Đơn hàng' },
  { to: '/admin/products', label: 'Sản phẩm' },
  { to: '/admin/categories', label: 'Danh mục' },
  { to: '/admin/revenue', label: 'Doanh thu' },
  { to: '/admin/accounts', label: 'Tài khoản' },
  { to: '/admin/activities', label: 'Lịch sử' },
]

// Nhân viên thấy mọi mục, trừ Doanh thu.
const staffMenu = adminMenu.filter((item) => item.to !== '/admin/revenue')

// Thanh menu xanh dưới header. Nhân viên đang ở trang quản trị thì thấy menu quản trị.
export default function MainNav() {
  const { pathname } = useLocation()
  const isStaff = useIsStaff()
  const isAdmin = useIsAdmin()
  const isAdminPage = isStaff && pathname.startsWith('/admin')
  const managementMenu = isAdmin ? adminMenu : staffMenu
  const menu = isAdminPage ? managementMenu : shopMenu

  return (
    <nav aria-label={isAdminPage ? 'Menu quản trị' : 'Menu chính'} className="bg-brand text-white">
      <div className="mx-auto flex max-w-6xl overflow-x-auto px-4">
        {/* NavLink tự biết mình có đang là trang hiện tại không.
            Mục đang chọn chỉ thêm gạch chân, không in đậm, vì chữ đậm rộng hơn sẽ đẩy các mục bên cạnh. */}
        {menu.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            className={({ isActive }) =>
              `border-y-4 border-transparent px-4 py-2 whitespace-nowrap hover:bg-brand-dark ${isActive ? 'border-b-white bg-brand-dark' : ''}`
            }
          >
            {item.label}
          </NavLink>
        ))}
      </div>
    </nav>
  )
}
