import type { ReactNode } from 'react'

type AdminPageHeaderProps = {
  title: string
  description?: string
  // Nút thêm hoặc form thêm của trang, nằm ngay dưới tiêu đề.
  children?: ReactNode
}

// Phần đầu dùng chung của các trang quản trị, để tiêu đề và nút thêm luôn nằm cùng một chỗ.
export default function AdminPageHeader({ title, description, children }: AdminPageHeaderProps) {
  return (
    <div className="mb-4">
      <h1 className="text-2xl font-bold">{title}</h1>
      {description && <p className="mt-2 text-gray-600">{description}</p>}
      {children && <div className="mt-4">{children}</div>}
    </div>
  )
}
