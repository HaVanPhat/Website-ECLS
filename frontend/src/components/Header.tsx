import { Link, useLocation } from 'react-router'
import { useAuthStore } from '../authStore.ts'
import { useCartStore } from '../cartStore.ts'
import MainNav from './MainNav.tsx'
import SearchBox from './SearchBox.tsx'

// Header chung của mọi trang, kể cả trang quản trị. Chỉ menu ở thanh xanh bên dưới là khác nhau.
export default function Header() {
  const session = useAuthStore((state) => state.session)
  const logout = useAuthStore((state) => state.logout)
  // Số món khác nhau trong giỏ, không phải tổng số lượng.
  const cartCount = useCartStore((state) => state.items.length)
  const location = useLocation()

  // Nhớ trang đang xem để đăng nhập xong thì quay lại đúng trang đó.
  // Đang ở trang đăng nhập hoặc đăng ký thì giữ nguyên trang đã nhớ trước đó.
  const isAuthPage = location.pathname === '/login' || location.pathname === '/register'
  const loginState = isAuthPage ? location.state : { from: location.pathname + location.search }

  return (
    <header>
      <div className="bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-2 gap-y-3 px-4 py-3 md:gap-4">
          <Link to="/">
            {/* width, height cho trình duyệt biết tỉ lệ logo, để giữ sẵn chỗ khi ảnh chưa tải xong. */}
            <img
              src="/logo-ngang.svg"
              alt="ECLS, về trang chủ"
              width={1184}
              height={192}
              className="h-12 w-auto md:h-14"
            />
          </Link>

          {/* Trên điện thoại, ô tìm kiếm xuống dòng riêng cho đủ rộng. */}
          <div className="order-last w-full md:order-none md:w-auto md:min-w-48 md:flex-1">
            <SearchBox />
          </div>

          <div className="ml-auto flex flex-wrap items-center justify-end gap-2 text-sm whitespace-nowrap md:text-base">
            <Link
              to="/cart"
              className="rounded-md border border-brand px-2 py-2 text-brand-dark hover:bg-brand-light"
            >
              Giỏ hàng{cartCount > 0 && ` (${cartCount})`}
            </Link>
            {session?.user.roles.includes('Customer') && (
              <>
                <Link
                  to="/orders"
                  className="rounded-md border border-brand px-2 py-2 text-brand-dark hover:bg-brand-light"
                >
                  Đơn hàng
                </Link>
                <Link
                  to="/addresses"
                  className="rounded-md border border-brand px-2 py-2 text-brand-dark hover:bg-brand-light"
                >
                  Địa chỉ
                </Link>
              </>
            )}
            {session?.user.roles.includes('Staff') && (
              <Link
                to="/admin"
                className="rounded-md border border-brand px-2 py-2 text-brand-dark hover:bg-brand-light"
              >
                Quản trị
              </Link>
            )}
            {session ? (
              <>
                {/* Điện thoại không đủ chỗ nên ẩn tên. Màn hình lớn thì tên dài được cắt bớt. */}
                <span title={session.user.fullName} className="hidden max-w-28 truncate font-medium md:inline">
                  {session.user.fullName}
                </span>
                <button
                  type="button"
                  onClick={logout}
                  className="cursor-pointer rounded-md bg-brand px-2 py-2 text-white hover:bg-brand-dark"
                >
                  Đăng xuất
                </button>
              </>
            ) : (
              <Link
                to="/login"
                state={loginState}
                className="rounded-md bg-brand px-2 py-2 text-white hover:bg-brand-dark"
              >
                Đăng nhập
              </Link>
            )}
          </div>
        </div>
      </div>
      <MainNav />
    </header>
  )
}
