import type { OrderStatus } from '../types.ts'

// Backend gửi trạng thái bằng tiếng Anh, ở đây đổi sang chữ tiếng Việt và màu tương ứng.
const statusStyles = {
  Pending: { label: 'Chờ xác nhận', className: 'bg-gray-200 text-gray-800' },
  Confirmed: { label: 'Đã xác nhận', className: 'bg-blue-100 text-brand-dark' },
  Shipping: { label: 'Đang giao', className: 'bg-blue-100 text-brand-dark' },
  Completed: { label: 'Hoàn thành', className: 'bg-brand text-white' },
  Cancelled: { label: 'Đã hủy', className: 'bg-red-100 text-red-800' },
}

type OrderStatusBadgeProps = {
  status: OrderStatus
}

export default function OrderStatusBadge({ status }: OrderStatusBadgeProps) {
  const { label, className } = statusStyles[status]

  return <span className={`rounded-full px-3 py-1 text-sm font-medium whitespace-nowrap ${className}`}>{label}</span>
}
