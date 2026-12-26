import type { ReactNode } from 'react'
import { Link, useMatch } from 'react-router'
import UnseenBadge from './UnseenBadge.tsx'

type HeaderToggleProps = {
  to: string
  // Số việc chưa xem, hiện ở góc phải của nút.
  unseenCount?: number
  children: ReactNode
}

// Nút bật tắt trên header: bấm lần đầu thì mở trang và nút thành màu xanh, bấm lần nữa thì về trang chủ.
export default function HeaderToggle({ to, unseenCount = 0, children }: HeaderToggleProps) {
  // Màu dựa theo địa chỉ, nhờ vậy tải lại trang hay bấm Quay lại vẫn đúng.
  // Dấu /* để các trang con như /admin/products cũng được tính.
  const isOpen = useMatch(`${to}/*`) !== null

  return (
    <Link
      to={isOpen ? '/' : to}
      aria-current={isOpen ? 'true' : undefined}
      className={`relative flex items-center gap-2 rounded-md border border-brand px-3 py-2 ${isOpen ? 'bg-brand text-white hover:bg-brand-dark' : 'text-brand-dark hover:bg-brand-light'}`}
    >
      {children}
      <UnseenBadge count={unseenCount} className="-top-2 -right-2" />
    </Link>
  )
}
