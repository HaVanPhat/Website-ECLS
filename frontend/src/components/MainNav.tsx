import { NavLink, useLocation, useMatch } from 'react-router'
import { useIsAdmin, useIsStaff } from '../authStore.ts'
import { useUnseenTaskCount } from '../useUnseenTaskCount.ts'
import UnseenBadge from './UnseenBadge.tsx'

const shopMenu = [
  { to: '/', label: 'Sản phẩm' },
  { to: '/about', label: 'Giới thiệu' },
]

const adminMenu = [
  { to: '/admin/orders', label: 'Đơn hàng' },
  { to: '/admin/products', label: 'Sản phẩm' },
  { to: '/admin/categories', label: 'Danh mục' },
  { to: '/admin/tasks', label: 'Công việc' },
  { to: '/admin/revenue', label: 'Doanh thu' },
  { to: '/admin/accounts', label: 'Tài khoản' },
  { to: '/admin/activities', label: 'Lịch sử' },
]

const profileMenu = [
  { to: '/profile', label: 'Thông tin' },
  { to: '/profile/settings', label: 'Cài đặt' },
]

// Nhân viên thấy mọi mục, trừ Doanh thu.
const staffMenu = adminMenu.filter((item) => item.to !== '/admin/revenue')

// Thanh menu xanh dưới header, đổi theo trang đang mở: mua hàng, quản trị hoặc trang cá nhân.
export default function MainNav() {
  const { pathname } = useLocation()
  const isStaff = useIsStaff()
  const isAdmin = useIsAdmin()
  const isAdminPage = isStaff && pathname.startsWith('/admin')
  const unseenCount = useUnseenTaskCount()
  const managementMenu = isAdmin ? adminMenu : staffMenu
  // Đang xem trang cá nhân của một tài khoản, mở từ trang quản trị.
  const accountId = useMatch('/admin/accounts/:id/*')?.params.id
  const accountMenu = [
    { to: `/admin/accounts/${accountId}`, label: 'Thông tin' },
    // Chỉ quản trị viên thay đổi được tài khoản của người khác.
    ...(isAdmin ? [{ to: `/admin/accounts/${accountId}/settings`, label: 'Cài đặt' }] : []),
  ]

  let menu = shopMenu
  let menuName = 'Menu chính'
  if (pathname.startsWith('/profile')) {
    menu = profileMenu
    menuName = 'Menu trang cá nhân'
  } else if (isAdminPage && accountId) {
    menu = accountMenu
    menuName = 'Menu tài khoản'
  } else if (isAdminPage) {
    menu = managementMenu
    menuName = 'Menu quản trị'
  }

  return (
    <nav aria-label={menuName} className="flow-root bg-brand text-white">
      {/* overflow-x-auto cắt mọi thứ nằm ngoài khung. Nới khung lên trên 8px để số ở góc mục Công việc không bị cắt.
          flow-root ở thẻ nav giữ cho thanh xanh không cao lên theo. */}
      <div className="mx-auto -mt-2 flex max-w-6xl overflow-x-auto px-4 pt-2">
        {/* NavLink tự biết mình có đang là trang hiện tại không.
            Mục đang chọn chỉ thêm gạch chân, không in đậm, vì chữ đậm rộng hơn sẽ đẩy các mục bên cạnh. */}
        {menu.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            // Mục Cài đặt nằm trong địa chỉ của mục Thông tin, nên Thông tin chỉ sáng khi đúng y địa chỉ.
            end={item.label === 'Thông tin'}
            // Chỉ mục Công việc có relative, nhờ vậy số ở góc luôn nằm trên nền của mục bên cạnh.
            className={({ isActive }) =>
              `border-y-4 border-transparent px-4 py-2 whitespace-nowrap hover:bg-brand-dark ${isActive ? 'border-b-white bg-brand-dark' : ''} ${item.to === '/admin/tasks' ? 'relative' : ''}`
            }
          >
            {item.label}
            {item.to === '/admin/tasks' && <UnseenBadge count={unseenCount} className="-top-2 -right-1" />}
          </NavLink>
        ))}
      </div>
    </nav>
  )
}
