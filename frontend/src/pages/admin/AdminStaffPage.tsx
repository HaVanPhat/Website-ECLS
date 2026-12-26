import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getStaff } from '../../api.ts'
import StaffForm from '../../components/admin/StaffForm.tsx'
import StaffRow from '../../components/admin/StaffRow.tsx'

export default function AdminStaffPage() {
  const [isAdding, setIsAdding] = useState(false)
  // Email của tài khoản vừa tạo xong, để nhắc đưa mật khẩu cho nhân viên.
  const [createdEmail, setCreatedEmail] = useState<string | null>(null)
  const staffQuery = useQuery({ queryKey: ['admin-staff'], queryFn: getStaff })

  function openForm() {
    setCreatedEmail(null)
    setIsAdding(true)
  }

  function handleCreated(email: string) {
    setCreatedEmail(email)
    setIsAdding(false)
  }

  return (
    <>
      <title>Quản lý nhân viên | ECLS</title>
      <h1 className="mb-2 text-2xl font-bold">Nhân viên</h1>
      <p className="mb-4 text-gray-600">Tài khoản bị khóa không dùng được cho tới khi bạn mở khóa.</p>

      <div className="mb-4 space-y-3">
        {createdEmail && (
          <p role="status" className="rounded-lg bg-white p-4 shadow-sm">
            Đã tạo tài khoản <strong className="wrap-anywhere">{createdEmail}</strong>. Hãy gửi email và mật khẩu này
            cho nhân viên.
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
