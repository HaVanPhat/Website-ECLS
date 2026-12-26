type UnseenBadgeProps = {
  count: number
  // Vị trí so với nút hoặc mục menu chứa nó.
  className: string
}

// Số việc chưa xem. Đặt absolute để số hiện ra hay mất đi thì nút không đổi kích thước.
// Phần tử chứa nó phải có class relative.
export default function UnseenBadge({ count, className }: UnseenBadgeProps) {
  if (count === 0) return null

  return (
    <span
      className={`absolute min-w-5 rounded-full bg-red-700 px-1 text-center text-xs leading-5 font-semibold text-white ${className}`}
    >
      <span aria-hidden="true">{count > 9 ? '9+' : count}</span>
      <span className="sr-only">, {count} việc chưa xem</span>
    </span>
  )
}
