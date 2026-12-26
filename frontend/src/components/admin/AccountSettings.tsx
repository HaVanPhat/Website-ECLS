import { useState } from 'react'
import { actionLabels, getAccountActions } from '../../accountLabels.ts'
import type { Account, AccountAction } from '../../types.ts'
import AccountActionForm from './AccountActionForm.tsx'

type AccountSettingsProps = {
  account: Account
}

// Mục Cài đặt khi quản trị viên xem tài khoản của người khác: khóa, mở khóa, đưa lên, gỡ quyền.
// Không sửa được họ tên, ảnh hay mật khẩu, vì những thứ đó là của chủ tài khoản.
export default function AccountSettings({ account }: AccountSettingsProps) {
  // Việc đang chờ xác nhận, null là chưa bấm nút nào.
  const [confirming, setConfirming] = useState<AccountAction | null>(null)
  const [notice, setNotice] = useState('')
  const actions = getAccountActions(account)

  function finish(message: string) {
    setConfirming(null)
    setNotice(message)
  }

  return (
    <section className="max-w-xl rounded-lg bg-white p-4 shadow-sm md:p-6">
      <h2 className="mb-4 text-lg font-semibold">Quản lý tài khoản</h2>
      {notice && (
        <p role="status" className="mb-4 wrap-anywhere text-brand-dark">
          {notice}
        </p>
      )}
      {actions.length === 0 && <p>Không khóa hay gỡ quyền được tài khoản quản trị viên.</p>}
      {confirming ? (
        <AccountActionForm
          account={account}
          action={confirming}
          onDone={finish}
          onClose={() => setConfirming(null)}
        />
      ) : (
        <div className="flex flex-wrap gap-3">
          {actions.map((action) => (
            <button
              key={action}
              type="button"
              onClick={() => {
                setNotice('')
                setConfirming(action)
              }}
              className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand"
            >
              {actionLabels[action]}
            </button>
          ))}
        </div>
      )}
    </section>
  )
}
