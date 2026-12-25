import { useQuery } from '@tanstack/react-query'
import { Link, Navigate, useSearchParams } from 'react-router'
import { getOrders } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import OrderStatusBadge from '../components/OrderStatusBadge.tsx'
import Pagination from '../components/Pagination.tsx'
import { formatDateTime, formatOrderItem, formatPrice } from '../format.ts'

// Đơn nhiều món chỉ hiện vài món đầu cho gọn, xem đủ ở trang chi tiết.
const maxVisibleItems = 2

export default function OrderListPage() {
  const session = useAuthStore((state) => state.session)
  const [searchParams] = useSearchParams()
  // Địa chỉ có thể bị gõ sai, ví dụ ?page=abc, khi đó coi như trang 1.
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  const ordersQuery = useQuery({
    // Có mã tài khoản trong tên dữ liệu, để đổi tài khoản thì không thấy đơn của người trước.
    queryKey: ['orders', session?.user.id, page],
    queryFn: () => getOrders(page),
    // Chưa đăng nhập thì không gọi API.
    enabled: session !== null,
  })

  if (!session) return <Navigate to="/login" state={{ from: '/orders' }} replace />

  return (
    <>
      <title>Đơn hàng của tôi | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Đơn hàng của tôi</h1>

      {ordersQuery.isPending && <p>Đang tải đơn hàng...</p>}
      {ordersQuery.isError && (
        <p role="alert" className="text-red-700">
          {ordersQuery.error.message}
        </p>
      )}
      {ordersQuery.data?.items.length === 0 && (
        <p>
          Không có đơn hàng nào.{' '}
          <Link to="/" className="text-brand-dark underline">
            Xem sản phẩm
          </Link>
        </p>
      )}

      {ordersQuery.data && (
        <>
          <ul className="space-y-3">
            {ordersQuery.data.items.map((order) => (
              <li key={order.id}>
                <Link
                  to={`/orders/${order.id}`}
                  className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-white p-4 shadow-sm hover:shadow-md"
                >
                  <div>
                    {order.items.slice(0, maxVisibleItems).map((item) => (
                      <p key={`${item.productName} ${item.variantName}`} className="font-semibold">
                        {formatOrderItem(item)}
                      </p>
                    ))}
                    {order.items.length > maxVisibleItems && (
                      <p>và {order.items.length - maxVisibleItems} món khác</p>
                    )}
                    <p className="mt-1 text-sm text-gray-600">Đặt lúc {formatDateTime(order.createdAt)}</p>
                  </div>
                  <div className="flex items-center gap-4">
                    <OrderStatusBadge status={order.status} />
                    <p className="text-right font-semibold text-brand-dark md:min-w-28">
                      {formatPrice(order.totalAmount)}
                    </p>
                  </div>
                </Link>
              </li>
            ))}
          </ul>
          <Pagination page={ordersQuery.data.page} totalPages={ordersQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
