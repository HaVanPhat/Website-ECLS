import { useState } from 'react'
import { actionLabels, roleLabels } from '../../accountLabels.ts'
import { formatDateTime } from '../../format.ts'
import type { Account, AccountAction } from '../../types.ts'
import AccountActionForm from './AccountActionForm.tsx'

type AccountRowProps = {
  account: Account
  // Nhân viên chỉ xem nên không có cột Thao tác.
  canManage: boolean
  onDone: (message: string) => void
}

// Những nút hiện ở mỗi dòng. Không đổi được quản trị viên, nên không có nút nào; backend cũng từ chối.
function getActions(account: Account): AccountAction[] {
  if (account.role === 'Admin') return []
  return [account.status === 'Locked' ? 'unlock' : 'lock', account.role === 'Staff' ? 'demote' : 'promote']
}

export default function AccountRow({ account, canManage, onDone }: AccountRowProps) {
  // Việc đang chờ xác nhận, null là chưa bấm nút nào.
  const [confirming, setConfirming] = useState<AccountAction | null>(null)

  function finish(message: string) {
    setConfirming(null)
    onDone(message)
  }

  return (
    <>
      <tr>
        <td className="px-4 py-3">
          <p className="max-w-60 truncate font-semibold" title={account.fullName}>
            {account.fullName}
          </p>
          <p className="max-w-60 truncate text-sm text-gray-600" title={account.email}>
            {account.email}
          </p>
        </td>
        <td className="px-4 py-3">{roleLabels[account.role]}</td>
        <td className="px-4 py-3">{formatDateTime(account.createdAt)}</td>
        <td className="px-4 py-3">
          {account.status === 'Locked' ? <span className="font-medium text-red-700">Đã khóa</span> : 'Đang hoạt động'}
        </td>
        {canManage && (
          <td className="px-4 py-3">
            <div className="flex items-center gap-2">
              {getActions(account).map((action) => (
                <button
                  key={action}
                  type="button"
                  aria-label={`${actionLabels[action]}: ${account.fullName}`}
                  aria-expanded={confirming === action}
                  onClick={() => setConfirming(action)}
                  className="cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand"
                >
                  {actionLabels[action]}
                </button>
              ))}
            </div>
          </td>
        )}
      </tr>
      {confirming && (
        <tr className="bg-gray-50">
          <td colSpan={5} className="px-4 py-3 whitespace-normal">
            {/* Đổi key thì React tạo lại form, nên bấm sang nút khác không còn câu báo lỗi cũ. */}
            <AccountActionForm
              key={confirming}
              account={account}
              action={confirming}
              onDone={finish}
              onClose={() => setConfirming(null)}
            />
          </td>
        </tr>
      )}
    </>
  )
}
