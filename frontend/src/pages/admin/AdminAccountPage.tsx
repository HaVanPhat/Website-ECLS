import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { roleLabels } from '../../accountLabels.ts'
import { getAccounts } from '../../api.ts'
import { useIsAdmin } from '../../authStore.ts'
import AccountRow from '../../components/admin/AccountRow.tsx'
import AdminFilter from '../../components/admin/AdminFilter.tsx'
import StaffForm from '../../components/admin/StaffForm.tsx'
import Pagination from '../../components/Pagination.tsx'

const filterSelects = [
  {
    name: 'role',
    label: 'Lọc theo vai trò',
    allLabel: 'Mọi vai trò',
    options: Object.entries(roleLabels).map(([value, label]) => ({ value, label })),
  },
  {
    name: 'status',
    label: 'Lọc theo trạng thái',
    allLabel: 'Mọi trạng thái',
    options: [
      { value: 'Active', label: 'Đang hoạt động' },
      { value: 'Locked', label: 'Đã khóa' },
    ],
  },
]

export default function AdminAccountPage() {
  // Nhân viên chỉ xem. Ẩn nút cho gọn, còn chặn thật là ở backend.
  const canManage = useIsAdmin()
  const [searchParams] = useSearchParams()
  const role = searchParams.get('role') ?? ''
  const status = searchParams.get('status') ?? ''
  const search = searchParams.get('search') ?? ''
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  const [isAdding, setIsAdding] = useState(false)
  // Câu báo sau khi làm xong một việc, nhắc quản trị viên việc cần làm tiếp.
  const [notice, setNotice] = useState<string | null>(null)

  const accountsQuery = useQuery({
    queryKey: ['admin-accounts', role, status, search, page],
    queryFn: () => getAccounts(role, status, search, page),
  })

  function openForm() {
    setNotice(null)
    setIsAdding(true)
  }

  function handleCreated(email: string) {
    setNotice(`Đã tạo tài khoản ${email}. Hãy gửi email và mật khẩu này cho nhân viên.`)
    setIsAdding(false)
  }

  return (
    <>
      <title>Quản lý tài khoản | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Tài khoản</h1>

      {canManage && (
        <div className="mb-4 space-y-3">
          {notice && (
            <p role="status" className="rounded-lg bg-white p-4 wrap-anywhere shadow-sm">
              {notice}
            </p>
          )}
          {isAdding ? (
            <StaffForm onCreated={handleCreated} onClose={() => setIsAdding(false)} />
          ) : (
            <button
              type="button"
              onClick={openForm}
              className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
            >
              Thêm nhân viên
            </button>
          )}
        </div>
      )}

      <AdminFilter selects={filterSelects} searchLabel="Tìm theo email hoặc họ tên" />

      {accountsQuery.isPending && <p>Đang tải tài khoản...</p>}
      {accountsQuery.isError && (
        <p role="alert" className="text-red-700">
          {accountsQuery.error.message}
        </p>
      )}
      {accountsQuery.data?.items.length === 0 && <p>Không có tài khoản nào phù hợp.</p>}

      {accountsQuery.data && accountsQuery.data.items.length > 0 && (
        <>
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
            <table className="w-full text-left whitespace-nowrap">
              <thead className="border-b border-gray-200 bg-gray-50 text-sm">
                <tr>
                  <th className="px-4 py-3">Tài khoản</th>
                  <th className="px-4 py-3">Vai trò</th>
                  <th className="px-4 py-3">Ngày tạo</th>
                  <th className="px-4 py-3">Trạng thái</th>
                  {canManage && <th className="px-4 py-3">Thao tác</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-200">
                {accountsQuery.data.items.map((account) => (
                  <AccountRow key={account.id} account={account} canManage={canManage} onDone={setNotice} />
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={accountsQuery.data.page} totalPages={accountsQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
