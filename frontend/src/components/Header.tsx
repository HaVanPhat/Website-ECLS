import { Link } from 'react-router'
import CategoryNav from './CategoryNav.tsx'
import SearchBox from './SearchBox.tsx'

export default function Header() {
  return (
    <header>
      <div className="bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-x-2 gap-y-3 px-4 py-3 md:gap-4">
          <Link to="/">
            <img src="/logo-ngang.svg" alt="ECLS, về trang chủ" className="h-10 md:h-14" />
          </Link>

          {/* Trên điện thoại, ô tìm kiếm xuống dòng riêng cho đủ rộng. */}
          <div className="order-last w-full md:order-none md:w-auto md:flex-1">
            <SearchBox />
          </div>

          {/* Giữ chỗ, làm thật cùng chức năng đăng nhập và giỏ hàng. */}
          <div className="ml-auto flex gap-2 text-sm md:text-base">
            <button
              type="button"
              disabled
              title="Sắp có"
              className="rounded-md border border-brand px-2 py-2 md:px-3 text-brand-dark disabled:opacity-60"
            >
              Giỏ hàng
            </button>
            <button
              type="button"
              disabled
              title="Sắp có"
              className="rounded-md bg-brand px-2 py-2 md:px-3 text-white disabled:opacity-60"
            >
              Đăng nhập
            </button>
          </div>
        </div>
      </div>
      <CategoryNav />
    </header>
  )
}
