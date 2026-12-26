import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { getAdminOrders } from '../../api.ts'
import AdminFilter from '../../components/admin/AdminFilter.tsx'
import AdminPageHeader from '../../components/admin/AdminPageHeader.tsx'
import OrderStatusBadge from '../../components/OrderStatusBadge.tsx'
import Pagination from '../../components/Pagination.tsx'
import { formatDateTime, formatPrice } from '../../format.ts'

const statusOptions = [
  { value: 'Pending', label: 'Chờ xác nhận' },
  { value: 'Confirmed', label: 'Đã xác nhận' },
  { value: 'Shipping', label: 'Đang giao' },
  { value: 'Completed', label: 'Hoàn thành' },
  { value: 'Cancelled', label: 'Đã hủy' },
]

export default function AdminOrderListPage() {
  const [searchParams] = useSearchParams()
  const status = searchParams.get('status') ?? ''
  const search = searchParams.get('search') ?? ''
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  const ordersQuery = useQuery({
    queryKey: ['admin-orders', status, search, page],
    queryFn: () => getAdminOrders(status, search, page),
  })

  return (
    <>
      <title>Quản lý đơn hàng | ECLS</title>
      <AdminPageHeader title="Đơn hàng" />
      <AdminFilter
        selects={[
          { name: 'status', label: 'Lọc theo trạng thái', allLabel: 'Mọi trạng thái', options: statusOptions },
        ]}
        searchLabel="Tìm theo mã đơn, tên hoặc số điện thoại người nhận"
      />

      {ordersQuery.isPending && <p>Đang tải đơn hàng...</p>}
      {ordersQuery.isError && (
        <p role="alert" className="text-red-700">
          {ordersQuery.error.message}
        </p>
      )}
      {ordersQuery.data?.items.length === 0 && <p>Không có đơn hàng nào phù hợp.</p>}

      {ordersQuery.data && ordersQuery.data.items.length > 0 && (
        <>
          {/* Màn hình hẹp thì kéo ngang bảng, không làm vỡ cả trang. */}
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
            <table className="w-full text-left whitespace-nowrap">
              <thead className="border-b border-gray-200 bg-gray-50 text-sm">
                <tr>
                  <th className="px-4 py-3">Mã đơn</th>
                  <th className="px-4 py-3">Người nhận</th>
                  <th className="px-4 py-3">Đặt lúc</th>
                  <th className="px-4 py-3 text-right">Tổng tiền</th>
                  <th className="px-4 py-3">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-200">
                {ordersQuery.data.items.map((order) => (
                  <tr key={order.id} className="hover:bg-brand-light">
                    <td className="px-4 py-3">
                      <Link to={`/admin/orders/${order.id}`} className="font-semibold text-brand-dark underline">
                        #{order.id}
                      </Link>
                    </td>
                    <td className="px-4 py-3">
                      <p className="max-w-60 truncate" title={order.receiverName}>
                        {order.receiverName}
                      </p>
                      <p className="text-sm text-gray-600">{order.receiverPhone}</p>
                    </td>
                    <td className="px-4 py-3">{formatDateTime(order.createdAt)}</td>
                    <td className="px-4 py-3 text-right font-semibold">{formatPrice(order.totalAmount)}</td>
                    <td className="px-4 py-3">
                      <OrderStatusBadge status={order.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={ordersQuery.data.page} totalPages={ordersQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
