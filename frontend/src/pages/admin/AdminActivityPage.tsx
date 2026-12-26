import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { roleLabels } from '../../accountLabels.ts'
import { activityLabels } from '../../activityLabels.ts'
import { getActivities } from '../../api.ts'
import ActivityRow from '../../components/admin/ActivityRow.tsx'
import AdminFilter from '../../components/admin/AdminFilter.tsx'
import DateRangeFilter from '../../components/admin/DateRangeFilter.tsx'
import Pagination from '../../components/Pagination.tsx'
import { addDays, getToday } from '../../dateRange.ts'

const filterSelects = [
  {
    name: 'role',
    label: 'Lọc theo vai trò',
    allLabel: 'Mọi vai trò',
    options: Object.entries(roleLabels).map(([value, label]) => ({ value, label })),
  },
  {
    name: 'action',
    label: 'Lọc theo hành động',
    allLabel: 'Mọi hành động',
    options: Object.entries(activityLabels).map(([value, label]) => ({ value, label })),
  },
]

export default function AdminActivityPage() {
  const [searchParams] = useSearchParams()
  const filter = {
    // Mới mở trang thì xem 7 ngày gần nhất.
    from: searchParams.get('from') ?? addDays(getToday(), -6),
    to: searchParams.get('to') ?? getToday(),
    role: searchParams.get('role') ?? '',
    action: searchParams.get('action') ?? '',
    search: searchParams.get('search') ?? '',
  }
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  const activitiesQuery = useQuery({
    queryKey: ['admin-activities', filter, page],
    queryFn: () => getActivities(filter, page),
  })

  return (
    <>
      <title>Lịch sử hoạt động | ECLS</title>
      <h1 className="mb-2 text-2xl font-bold">Lịch sử hoạt động</h1>
      <p className="mb-4 text-gray-600">Ai đã làm gì và lúc nào, mới nhất ở trên. Vai trò là vai trò của người đó vào lúc làm.</p>

      <DateRangeFilter from={filter.from} to={filter.to} />
      <AdminFilter selects={filterSelects} searchLabel="Tìm người dùng theo email hoặc họ tên" />

      {activitiesQuery.isPending && <p>Đang tải lịch sử...</p>}
      {activitiesQuery.isError && (
        <p role="alert" className="text-red-700">
          {activitiesQuery.error.message}
        </p>
      )}
      {activitiesQuery.data?.items.length === 0 && <p>Không có hoạt động nào phù hợp.</p>}

      {activitiesQuery.data && activitiesQuery.data.items.length > 0 && (
        <>
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
            <table className="w-full text-left">
              <thead className="border-b border-gray-200 bg-gray-50 text-sm whitespace-nowrap">
                <tr>
                  <th className="px-4 py-3">Thời gian</th>
                  <th className="px-4 py-3">Người dùng</th>
                  <th className="px-4 py-3">Vai trò</th>
                  <th className="px-4 py-3">Hành động</th>
                  <th className="px-4 py-3">Chi tiết</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-200">
                {activitiesQuery.data.items.map((activity) => (
                  <ActivityRow key={activity.key} activity={activity} />
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={activitiesQuery.data.page} totalPages={activitiesQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
