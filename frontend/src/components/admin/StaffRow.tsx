import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { changeStaff } from '../../api.ts'
import { formatDateTime } from '../../format.ts'
import type { StaffAccount, StaffAction } from '../../types.ts'

const buttonClass =
  'cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

const actionLabels: Record<StaffAction, string> = {
  lock: 'Khóa',
  unlock: 'Mở khóa',
  demote: 'Gỡ quyền',
}

// Một dòng trong bảng nhân viên. Việc nào cũng hỏi lại một lần, tránh bấm nhầm.
export default function StaffRow({ staff }: { staff: StaffAccount }) {
  const queryClient = useQueryClient()
  // Việc đang chờ xác nhận, null là chưa bấm nút nào.
  const [confirming, setConfirming] = useState<StaffAction | null>(null)
  const change = useMutation({
    mutationFn: (action: StaffAction) => changeStaff(staff.id, action),
    // Chờ tải lại danh sách rồi mới đóng câu hỏi, để chữ trên nút không đổi giữa chừng.
    onSettled: async () => {
      await queryClient.invalidateQueries({ queryKey: ['admin-staff'] })
      setConfirming(null)
    },
  })

  // Đang khóa thì chưa gỡ quyền được, vì khách không hiện ở trang này nên sẽ không còn chỗ mở khóa.
  const actions: StaffAction[] = staff.isLocked ? ['unlock'] : ['lock', 'demote']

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
        {/* Không đổi được quản trị viên, nên không có nút. Backend cũng từ chối nếu cố gọi. */}
        {!staff.isAdmin && (
          <div className="flex items-center gap-2">
            {confirming ? (
              <>
                <button
                  type="button"
                  disabled={change.isPending}
                  onClick={() => change.mutate(confirming)}
                  className={`cursor-pointer rounded-md px-3 py-2 text-white disabled:cursor-default disabled:opacity-60 ${confirming === 'unlock' ? 'bg-brand hover:bg-brand-dark' : 'bg-red-700 hover:bg-red-800'}`}
                >
                  Xác nhận {actionLabels[confirming].toLowerCase()}
                </button>
                <button
                  type="button"
                  disabled={change.isPending}
                  onClick={() => setConfirming(null)}
                  className={buttonClass}
                >
                  Thôi
                </button>
              </>
            ) : (
              actions.map((action) => (
                <button
                  key={action}
                  type="button"
                  aria-label={`${actionLabels[action]} ${staff.fullName}`}
                  onClick={() => setConfirming(action)}
                  className={buttonClass}
                >
                  {actionLabels[action]}
                </button>
              ))
            )}
          </div>
        )}
        {confirming === 'demote' && (
          <p className="mt-1 text-sm text-gray-600">Tài khoản trở lại là khách hàng, không bị xóa.</p>
        )}
        {change.isError && (
          <p role="alert" className="mt-1 text-sm whitespace-normal text-red-700">
            {change.error.message}
          </p>
        )}
      </td>
    </tr>
  )
}
