import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { getRevenue } from '../../api.ts'
import AdminPageHeader from '../../components/admin/AdminPageHeader.tsx'
import DateRangeFilter from '../../components/admin/DateRangeFilter.tsx'
import RevenueChart from '../../components/admin/RevenueChart.tsx'
import { addDays, getToday } from '../../dateRange.ts'
import { formatDate, formatPrice } from '../../format.ts'

export default function AdminRevenuePage() {
  const [searchParams] = useSearchParams()
  // Mới mở trang thì xem 30 ngày gần nhất.
  const to = searchParams.get('to') ?? getToday()
  const from = searchParams.get('from') ?? addDays(getToday(), -29)

  const revenueQuery = useQuery({
    queryKey: ['admin-revenue', from, to],
    queryFn: () => getRevenue(from, to),
  })
  const report = revenueQuery.data
  // Bảng chỉ hiện ngày có đơn cho ngắn, ngày mới nhất ở trên.
  const daysWithOrders = report?.days.filter((day) => day.orderCount > 0).reverse() ?? []

  return (
    <>
      <title>Doanh thu | ECLS</title>
      <AdminPageHeader
        title="Doanh thu"
        description="Tiền hàng của các đơn đã hoàn thành, tính theo ngày hoàn thành đơn."
      />
      <DateRangeFilter from={from} to={to} />

      {revenueQuery.isPending && <p>Đang tải doanh thu...</p>}
      {revenueQuery.isError && (
        <p role="alert" className="text-red-700">
          {revenueQuery.error.message}
        </p>
      )}

      {report && (
        <div className="space-y-4">
          <dl className="grid gap-4 sm:grid-cols-2">
            <div className="rounded-lg bg-white p-4 shadow-sm">
              <dt className="text-gray-600">Tổng doanh thu</dt>
              <dd className="text-3xl font-bold wrap-anywhere">{formatPrice(report.totalRevenue)}</dd>
            </div>
            <div className="rounded-lg bg-white p-4 shadow-sm">
              <dt className="text-gray-600">Số đơn hoàn thành</dt>
              <dd className="text-3xl font-bold">{report.orderCount}</dd>
            </div>
          </dl>

          {report.totalRevenue > 0 && <RevenueChart key={`${from}_${to}`} days={report.days} />}

          {daysWithOrders.length === 0 ? (
            <p>Không có đơn nào hoàn thành trong khoảng ngày này.</p>
          ) : (
            <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
              <table className="w-full text-left whitespace-nowrap">
                <caption className="px-4 py-3 text-left text-sm text-gray-600">Chỉ liệt kê những ngày có đơn.</caption>
                <thead className="border-y border-gray-200 bg-gray-50 text-sm">
                  <tr>
                    <th className="px-4 py-3">Ngày</th>
                    <th className="px-4 py-3 text-right">Số đơn</th>
                    <th className="px-4 py-3 text-right">Doanh thu</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-200 tabular-nums">
                  {daysWithOrders.map((day) => (
                    <tr key={day.date}>
                      <td className="px-4 py-3">{formatDate(day.date)}</td>
                      <td className="px-4 py-3 text-right">{day.orderCount}</td>
                      <td className="px-4 py-3 text-right font-semibold">{formatPrice(day.revenue)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </>
  )
}
