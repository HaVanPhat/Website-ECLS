import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getStaff } from '../../api.ts'
import StaffForm from '../../components/admin/StaffForm.tsx'
import StaffPromotePanel from '../../components/admin/StaffPromotePanel.tsx'
import StaffRow from '../../components/admin/StaffRow.tsx'
import type { StaffCandidate } from '../../types.ts'

export default function AdminStaffPage() {
  // Mỗi lúc chỉ mở một phần: tạo tài khoản mới, hoặc đưa khách lên. null là không mở.
  const [openPanel, setOpenPanel] = useState<'create' | 'promote' | null>(null)
  // Câu báo sau khi làm xong, nhắc quản trị viên việc cần làm tiếp.
  const [notice, setNotice] = useState<string | null>(null)
  const staffQuery = useQuery({ queryKey: ['admin-staff'], queryFn: getStaff })

  function open(panel: 'create' | 'promote') {
    setNotice(null)
    setOpenPanel(panel)
  }

  function finish(message: string) {
    setNotice(message)
    setOpenPanel(null)
  }

  function handlePromoted({ email, hasPassword }: StaffCandidate) {
    finish(
      hasPassword
        ? `${email} đã là nhân viên. Người này đăng nhập lại bằng mật khẩu đang dùng.`
        : `${email} đã là nhân viên. Hãy gửi mật khẩu vừa đặt cho nhân viên.`,
    )
  }

  return (
    <>
      <title>Quản lý nhân viên | ECLS</title>
      <h1 className="mb-2 text-2xl font-bold">Nhân viên</h1>
      <p className="mb-4 text-gray-600">
        Tài khoản bị khóa không dùng được cho tới khi bạn mở khóa. Gỡ quyền thì tài khoản trở lại là khách hàng.
      </p>

      <div className="mb-4 space-y-3">
        {notice && (
          <p role="status" className="rounded-lg bg-white p-4 wrap-anywhere shadow-sm">
            {notice}
          </p>
        )}
        {openPanel === 'create' && (
          <StaffForm
            onCreated={(email) => finish(`Đã tạo tài khoản ${email}. Hãy gửi email và mật khẩu này cho nhân viên.`)}
            onClose={() => setOpenPanel(null)}
          />
        )}
        {openPanel === 'promote' && (
          <StaffPromotePanel onPromoted={handlePromoted} onClose={() => setOpenPanel(null)} />
        )}
        {openPanel === null && (
          <div className="flex flex-wrap gap-3">
            <button
              type="button"
              onClick={() => open('create')}
              className="cursor-pointer rounded-md border border-brand bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
            >
              Thêm nhân viên
            </button>
            <button
              type="button"
              onClick={() => open('promote')}
              className="cursor-pointer rounded-md border border-brand bg-white px-6 py-3 font-medium text-brand-dark hover:bg-brand-light"
            >
              Đưa khách lên nhân viên
            </button>
          </div>
        )}
      </div>

      {staffQuery.isPending && <p>Đang tải danh sách nhân viên...</p>}
      {staffQuery.isError && (
        <p role="alert" className="text-red-700">
          {staffQuery.error.message}
        </p>
      )}

      {staffQuery.data && (
        <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
          <table className="w-full text-left whitespace-nowrap">
            <thead className="border-b border-gray-200 bg-gray-50 text-sm">
              <tr>
                <th className="px-4 py-3">Nhân viên</th>
                <th className="px-4 py-3">Vai trò</th>
                <th className="px-4 py-3">Ngày tạo</th>
                <th className="px-4 py-3">Trạng thái</th>
                <th className="px-4 py-3">Thao tác</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-200">
              {staffQuery.data.map((staff) => (
                <StaffRow key={staff.id} staff={staff} />
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
