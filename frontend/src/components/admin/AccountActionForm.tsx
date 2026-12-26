import { useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { actionLabels } from '../../accountLabels.ts'
import { changeAccount } from '../../api.ts'
import type { Account, AccountAction } from '../../types.ts'
import FormField from '../FormField.tsx'

type AccountActionFormProps = {
  account: Account
  action: AccountAction
  onDone: (message: string) => void
  onClose: () => void
}

// Nói rõ điều gì sẽ xảy ra trước khi quản trị viên xác nhận.
const explanations: Record<AccountAction, string> = {
  lock: 'Người này bị thoát ra và không đăng nhập được cho tới khi bạn mở khóa.',
  unlock: 'Người này đăng nhập lại được bình thường.',
  promote:
    'Người này sẽ quản lý được đơn hàng và sản phẩm, phải đăng nhập lại và không mua hàng bằng tài khoản này nữa.',
  demote: 'Tài khoản trở lại là khách hàng, không bị xóa. Người này phải đăng nhập lại.',
}

// Phần hỏi lại, hiện ngay dưới dòng của tài khoản.
export default function AccountActionForm({ account, action, onDone, onClose }: AccountActionFormProps) {
  const queryClient = useQueryClient()
  // Tài khoản tạo bằng Google chưa có mật khẩu, mà nhân viên chỉ đăng nhập bằng mật khẩu.
  const needsPassword = action === 'promote' && !account.hasPassword
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<{ password: string }>()

  async function onSubmit({ password }: { password?: string }) {
    try {
      await changeAccount(account.id, action, password)
    } catch (error) {
      setError('root', { message: (error as Error).message })
      return
    }
    const reminder = needsPassword ? ' Hãy gửi mật khẩu vừa đặt cho người này.' : ''
    onDone(`${actionLabels[action]}: đã xong với ${account.email}.${reminder}`)
    await queryClient.invalidateQueries({ queryKey: ['admin-accounts'] })
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate autoComplete="off" className="max-w-xl space-y-3">
      <p>{explanations[action]}</p>
      {needsPassword && (
        <>
          <p>Tài khoản này tạo bằng Google. Nhân viên phải đăng nhập bằng mật khẩu, nên bạn cần đặt mật khẩu.</p>
          <FormField
            label="Mật khẩu ban đầu (ít nhất 8 ký tự)"
            type="text"
            error={errors.password?.message}
            {...field('password', {
              required: 'Vui lòng nhập mật khẩu.',
              minLength: { value: 8, message: 'Mật khẩu phải có ít nhất 8 ký tự.' },
              maxLength: { value: 100, message: 'Mật khẩu tối đa 100 ký tự.' },
            })}
          />
        </>
      )}
      {errors.root && (
        <p role="alert" className="text-red-700">
          {errors.root.message}
        </p>
      )}
      <div className="flex gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className={`cursor-pointer rounded-md px-3 py-2 text-white disabled:cursor-default disabled:opacity-60 ${action === 'lock' || action === 'demote' ? 'bg-red-700 hover:bg-red-800' : 'bg-brand hover:bg-brand-dark'}`}
        >
          Xác nhận {actionLabels[action].toLowerCase()}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={onClose}
          className="cursor-pointer rounded-md border border-gray-300 bg-white px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Thôi
        </button>
      </div>
    </form>
  )
}
