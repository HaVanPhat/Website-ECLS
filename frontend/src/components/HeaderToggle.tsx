import type { ReactNode } from 'react'
import { Link, useMatch } from 'react-router'

type HeaderToggleProps = {
  to: string
  children: ReactNode
}

// Nút bật tắt trên header: bấm lần đầu thì mở trang và nút thành màu xanh, bấm lần nữa thì về trang chủ.
export default function HeaderToggle({ to, children }: HeaderToggleProps) {
  // Màu dựa theo địa chỉ, nhờ vậy tải lại trang hay bấm Quay lại vẫn đúng.
  // Dấu /* để các trang con như /admin/products cũng được tính.
  const isOpen = useMatch(`${to}/*`) !== null

  return (
    <Link
      to={isOpen ? '/' : to}
      aria-current={isOpen ? 'true' : undefined}
      className={`flex items-center gap-2 rounded-md border border-brand px-3 py-2 ${isOpen ? 'bg-brand text-white hover:bg-brand-dark' : 'text-brand-dark hover:bg-brand-light'}`}
    >
      {children}
    </Link>
  )
}
