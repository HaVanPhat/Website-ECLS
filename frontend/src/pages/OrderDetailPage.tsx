import { useQuery } from '@tanstack/react-query'
import { Link, Navigate, useParams } from 'react-router'
import { getOrder } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import CancelOrderForm from '../components/CancelOrderForm.tsx'
import OrderStatusBadge from '../components/OrderStatusBadge.tsx'
import { formatDateTime, formatPrice } from '../format.ts'

export default function OrderDetailPage() {
  const { id = '' } = useParams()
  const session = useAuthStore((state) => state.session)
  const orderQuery = useQuery({
    queryKey: ['order', session?.user.id, id],
    queryFn: () => getOrder(id),
    enabled: session !== null,
  })

  if (!session) return <Navigate to="/login" state={{ from: `/orders/${id}` }} replace />

  if (orderQuery.isPending) return <p>Đang tải đơn hàng...</p>

  const backLink = (
    <Link to="/orders" className="text-brand-dark underline">
      Về danh sách đơn hàng
    </Link>
  )

  if (orderQuery.isError) {
    return (
      <>
        <p role="alert" className="mb-4 text-red-700">
          {orderQuery.error.message}
        </p>
        {backLink}
      </>
    )
  }

  const order = orderQuery.data

  return (
    <>
      <title>{`Đơn #${order.id} | ECLS`}</title>
      {backLink}
      <div className="mt-3 flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Đơn #{order.id}</h1>
        <OrderStatusBadge status={order.status} />
      </div>
      <p className="mb-4 text-gray-600">Đặt lúc {formatDateTime(order.createdAt)}</p>
      {order.cancelReason && <p className="mb-4 wrap-anywhere">Lý do hủy: {order.cancelReason}</p>}

      <div className="mb-6 grid items-start gap-6 md:grid-cols-2">
        <section className="rounded-lg bg-white p-4 shadow-sm md:p-6">
          <h2 className="mb-3 text-lg font-semibold">Sản phẩm đã đặt</h2>
          <ul className="space-y-3">
            {order.items.map((item) => (
              <li key={item.productVariantId} className="flex justify-between gap-4">
                <div>
                  <p>{item.productName}</p>
                  <p className="text-sm text-gray-600">
                    {item.variantName}, {formatPrice(item.unitPrice)} x {item.quantity}
                  </p>
                </div>
                <p className="whitespace-nowrap">{formatPrice(item.lineTotal)}</p>
              </li>
            ))}
          </ul>
          <p className="mt-4 flex justify-between border-t border-gray-200 pt-4 text-lg font-semibold">
            <span>Tổng tiền</span>
            <span className="text-brand-dark">{formatPrice(order.totalAmount)}</span>
          </p>
        </section>

        <section className="space-y-1 rounded-lg bg-white p-4 wrap-anywhere shadow-sm md:p-6">
          <h2 className="mb-3 text-lg font-semibold">Thông tin nhận hàng</h2>
          <p>Người nhận: {order.receiverName}</p>
          <p>Số điện thoại: {order.receiverPhone}</p>
          <p>Địa chỉ: {order.receiverAddress}</p>
          {order.addressDetail && <p>Ghi chú địa chỉ: {order.addressDetail}</p>}
          {order.note && <p>Ghi chú đơn hàng: {order.note}</p>}
          <p>Thanh toán bằng tiền mặt khi nhận hàng (COD).</p>
        </section>
      </div>

      {/* Có key để sang đơn khác thì form bắt đầu lại từ đầu. */}
      <CancelOrderForm key={order.id} orderId={order.id} canCancel={order.canCancel} />
    </>
  )
}
