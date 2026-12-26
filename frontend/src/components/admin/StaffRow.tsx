import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { setStaffLocked } from '../../api.ts'
import { formatDateTime } from '../../format.ts'
import type { StaffAccount } from '../../types.ts'

const buttonClass =
  'cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

// Một dòng trong bảng nhân viên. Khóa hay mở khóa đều hỏi lại một lần, tránh bấm nhầm.
export default function StaffRow({ staff }: { staff: StaffAccount }) {
  const queryClient = useQueryClient()
  const [isConfirming, setIsConfirming] = useState(false)
  const action = staff.isLocked ? 'Mở khóa' : 'Khóa'
  const change = useMutation({
    mutationFn: () => setStaffLocked(staff.id, !staff.isLocked),
    // Chờ tải lại danh sách rồi mới đóng câu hỏi, để chữ trên nút không đổi giữa chừng.
    onSettled: async () => {
      await queryClient.invalidateQueries({ queryKey: ['admin-staff'] })
      setIsConfirming(false)
    },
  })

  return (
    <tr>
      <td className="px-4 py-3">
        <p className="max-w-60 truncate font-semibold" title={staff.fullName}>
          {staff.fullName}
        </p>
        <p className="max-w-60 truncate text-sm text-gray-600" title={staff.email}>
          {staff.email}
        </p>
      </td>
      <td className="px-4 py-3">{staff.isAdmin ? 'Quản trị viên' : 'Nhân viên'}</td>
      <td className="px-4 py-3">{formatDateTime(staff.createdAt)}</td>
      <td className="px-4 py-3">
        {staff.isLocked ? <span className="font-medium text-red-700">Đã khóa</span> : 'Đang hoạt động'}
      </td>
      <td className="px-4 py-3">
        {/* Quản trị viên không bị khóa, nên không có nút. Backend cũng từ chối nếu cố gọi. */}
        {!staff.isAdmin && (
          <div className="flex items-center gap-2">
            {isConfirming ? (
              <>
                <button
                  type="button"
                  disabled={change.isPending}
                  onClick={() => change.mutate()}
                  className={`cursor-pointer rounded-md px-3 py-2 text-white disabled:cursor-default disabled:opacity-60 ${staff.isLocked ? 'bg-brand hover:bg-brand-dark' : 'bg-red-700 hover:bg-red-800'}`}
                >
                  Xác nhận {action.toLowerCase()}
                </button>
                <button
                  type="button"
                  disabled={change.isPending}
                  onClick={() => setIsConfirming(false)}
                  className={buttonClass}
                >
                  Thôi
                </button>
              </>
            ) : (
              <button
                type="button"
                aria-label={`${action} tài khoản ${staff.fullName}`}
                onClick={() => setIsConfirming(true)}
                className={buttonClass}
              >
                {action}
              </button>
            )}
          </div>
        )}
        {change.isError && (
          <p role="alert" className="mt-1 text-sm text-red-700">
            {change.error.message}
          </p>
        )}
      </td>
    </tr>
  )
}
