import type { SubmitEvent } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router'

export default function SearchBox() {
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [searchParams] = useSearchParams()
  // Trang quản trị cũng dùng ?search= cho ô tìm riêng, nên chỉ lấy từ khóa khi đang ở trang sản phẩm.
  const currentSearch = pathname === '/' ? (searchParams.get('search') ?? '') : ''

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    // Mặc định form sẽ tải lại cả trang, nên phải chặn lại.
    event.preventDefault()
    const keyword = String(new FormData(event.currentTarget).get('search')).trim()
    navigate(keyword ? `/?${new URLSearchParams({ search: keyword })}` : '/')
  }

  return (
    <form onSubmit={handleSubmit} role="search" className="flex">
      {/* key đổi thì React tạo lại ô nhập, nhờ vậy chữ trong ô luôn khớp với địa chỉ. */}
      <input
        key={currentSearch}
        name="search"
        type="search"
        defaultValue={currentSearch}
        maxLength={200}
        placeholder="Tìm sản phẩm"
        aria-label="Tìm sản phẩm"
        className="min-w-0 flex-1 rounded-l-md border border-gray-300 px-3 py-2"
      />
      <button type="submit" className="rounded-r-md bg-brand px-4 py-2 text-white hover:bg-brand-dark">
        Tìm
      </button>
    </form>
  )
}
