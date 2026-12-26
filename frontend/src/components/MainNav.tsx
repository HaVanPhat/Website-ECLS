import { NavLink, useLocation } from 'react-router'
import { useAuthStore } from '../authStore.ts'

const shopMenu = [
  { to: '/', label: 'Sản phẩm' },
  { to: '/about', label: 'Giới thiệu' },
]

const adminMenu = [
  { to: '/admin/orders', label: 'Đơn hàng' },
  { to: '/admin/products', label: 'Sản phẩm' },
  { to: '/admin/categories', label: 'Danh mục' },
]

// Thanh menu xanh dưới header. Nhân viên đang ở trang quản trị thì thấy menu quản trị.
export default function MainNav() {
  const { pathname } = useLocation()
  const isStaff = useAuthStore((state) => state.session?.user.roles.includes('Staff'))
  const isAdminPage = isStaff && pathname.startsWith('/admin')
  const menu = isAdminPage ? adminMenu : shopMenu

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
