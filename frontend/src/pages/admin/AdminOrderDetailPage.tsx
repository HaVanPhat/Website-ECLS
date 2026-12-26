import { useQuery } from '@tanstack/react-query'
import { lazy, Suspense } from 'react'
import { Link, useParams } from 'react-router'
import { getAdminOrder } from '../../api.ts'
import NextStatusButton from '../../components/admin/NextStatusButton.tsx'
import CancelOrderForm from '../../components/CancelOrderForm.tsx'
import OrderStatusBadge from '../../components/OrderStatusBadge.tsx'
import { formatDateTime, formatPrice } from '../../format.ts'

// Chỉ tải thư viện bản đồ khi đơn có vị trí ghim.
const PinMap = lazy(() => import('../../components/PinMap.tsx'))

const cardClass = 'rounded-lg bg-white p-4 shadow-sm md:p-6'

export default function AdminOrderDetailPage() {
  const { id = '' } = useParams()
  const orderQuery = useQuery({ queryKey: ['admin-order', id], queryFn: () => getAdminOrder(id) })

  if (orderQuery.isPending) return <p>Đang tải đơn hàng...</p>

  const backLink = (
    <Link to="/admin/orders" className="text-brand-dark underline">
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
      <title>{`Quản lý đơn #${order.id} | ECLS`}</title>
      {backLink}
      <div className="mt-3 flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Đơn #{order.id}</h1>
        <OrderStatusBadge status={order.status} />
      </div>
      <p className="mb-4 text-gray-600">Đặt lúc {formatDateTime(order.createdAt)}</p>
      {order.cancelReason && <p className="mb-4 wrap-anywhere">Lý do hủy: {order.cancelReason}</p>}

      {/* Có key để sang đơn khác thì câu báo lỗi và form bắt đầu lại từ đầu. */}
      <div key={order.id} className="mb-6 flex flex-wrap items-start gap-3">
        <NextStatusButton orderId={order.id} nextStatus={order.nextStatus} />
        <CancelOrderForm orderId={order.id} canCancel={order.canCancel} isStaff />
      </div>

      <div className="grid items-start gap-6 md:grid-cols-2">
        <section className={cardClass}>
          <h2 className="mb-3 text-lg font-semibold">Sản phẩm</h2>
          <ul className="space-y-3">
            {order.items.map((item) => (
              <li key={item.productVariantId} className="flex justify-between gap-4">
                <div>
                  <Link to={`/admin/products/${item.productId}`} className="text-brand-dark underline">
                    {item.productName}
                  </Link>
                  <p className="text-sm text-gray-600">
                    {item.variantName}, {formatPrice(item.unitPrice)} x {item.quantity}
                  </p>
                </div>
                <p className="whitespace-nowrap">{formatPrice(item.lineTotal)}</p>
              </li>
            ))}
          </ul>
          <p className="mt-4 flex justify-between border-t border-gray-200 pt-4 text-lg font-semibold">
            <span>Tổng tiền (COD)</span>
            <span className="text-brand-dark">{formatPrice(order.totalAmount)}</span>
          </p>
        </section>

        <section className={`space-y-1 wrap-anywhere ${cardClass}`}>
          <h2 className="mb-3 text-lg font-semibold">Thông tin nhận hàng</h2>
          <p>Người nhận: {order.receiverName}</p>
          <p>Số điện thoại: {order.receiverPhone}</p>
          <p>Địa chỉ: {order.receiverAddress}</p>
          {order.addressDetail && <p>Ghi chú địa chỉ: {order.addressDetail}</p>}
          {order.note && <p>Ghi chú đơn hàng: {order.note}</p>}
          <p>
            Người đặt: {order.customerName}
            {order.customerEmail && ` (${order.customerEmail})`}
          </p>
        </section>

        <section className={cardClass}>
          <h2 className="mb-3 text-lg font-semibold">Lịch sử trạng thái</h2>
          <ol className="space-y-3">
            {order.statusHistories.map((history) => (
              <li key={history.toStatus} className="flex flex-wrap items-center gap-x-3 gap-y-1">
                <OrderStatusBadge status={history.toStatus} />
                <span className="text-sm text-gray-600">
                  {formatDateTime(history.changedAt)}, {history.changedByName}
                </span>
              </li>
            ))}
          </ol>
        </section>

        <section className={cardClass}>
          <h2 className="mb-3 text-lg font-semibold">Vị trí nhận hàng</h2>
          {order.latitude !== null && order.longitude !== null ? (
            <Suspense fallback={<p>Đang tải bản đồ...</p>}>
              <PinMap pin={{ latitude: order.latitude, longitude: order.longitude }} focus={null} />
            </Suspense>
          ) : (
            <p>Khách không ghim vị trí trên bản đồ.</p>
          )}
        </section>
      </div>
    </>
  )
}
