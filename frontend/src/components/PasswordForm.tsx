import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { ApiError, changePassword } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import { askBrowserToSavePassword } from '../savedAccount.ts'
import FormField from './FormField.tsx'

type PasswordFormProps = {
  email: string
  // false là tài khoản Google chưa có mật khẩu, khi đó không hỏi mật khẩu hiện tại.
  hasPassword: boolean
}

type PasswordFields = {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

// Form đổi mật khẩu, hoặc đặt mật khẩu lần đầu, ở trang cá nhân.
export default function PasswordForm({ email, hasPassword }: PasswordFormProps) {
  const queryClient = useQueryClient()
  const saveSession = useAuthStore((state) => state.login)
  const [message, setMessage] = useState('')
  const {
    register: field,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<PasswordFields>()

  async function onSubmit(form: PasswordFields) {
    try {
      // Phải lưu vé mới ngay, vì vé đang dùng vừa hết hiệu lực.
      saveSession(await changePassword(form.newPassword, hasPassword ? form.currentPassword : undefined))
    } catch (error) {
      // 400 là sai mật khẩu hiện tại, nên báo ngay dưới ô đó. Lỗi khác là lỗi chung của form.
      const isWrongPassword = hasPassword && error instanceof ApiError && error.status === 400
      setError(isWrongPassword ? 'currentPassword' : 'root', { message: (error as Error).message })
      return
    }

    askBrowserToSavePassword(email, form.newPassword)
    reset()
    setMessage(
      hasPassword
        ? 'Đã đổi mật khẩu. Các máy khác đang đăng nhập tài khoản này sẽ bị thoát.'
        : 'Đã đặt mật khẩu. Từ giờ bạn đăng nhập được bằng cả Google và mật khẩu.',
    )
    // Vừa đặt mật khẩu lần đầu thì form phải chuyển sang dạng đổi mật khẩu.
    await queryClient.invalidateQueries({ queryKey: ['profile'] })
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} onChange={() => setMessage('')} noValidate className="space-y-4">
      {!hasPassword && (
        <p>Tài khoản này đăng nhập bằng Google và chưa có mật khẩu. Đặt mật khẩu để đăng nhập được bằng cả hai cách.</p>
      )}

      {/* Ô ẩn này cho trình duyệt biết mật khẩu mới là của tài khoản nào, để cập nhật đúng chỗ đã lưu. */}
      <input type="email" name="username" autoComplete="username" value={email} readOnly className="hidden" />

      {hasPassword && (
        <FormField
          label="Mật khẩu hiện tại"
          type="password"
          autoComplete="current-password"
          error={errors.currentPassword?.message}
          {...field('currentPassword', { required: 'Vui lòng nhập mật khẩu hiện tại.' })}
        />
      )}
      <FormField
        label="Mật khẩu mới (ít nhất 8 ký tự)"
        type="password"
        autoComplete="new-password"
        error={errors.newPassword?.message}
        {...field('newPassword', {
          required: 'Vui lòng nhập mật khẩu mới.',
          minLength: { value: 8, message: 'Mật khẩu phải có ít nhất 8 ký tự.' },
          maxLength: { value: 100, message: 'Mật khẩu tối đa 100 ký tự.' },
        })}
      />
      <FormField
        label="Nhập lại mật khẩu mới"
        type="password"
        autoComplete="new-password"
        error={errors.confirmPassword?.message}
        {...field('confirmPassword', {
          validate: (value, form) => value === form.newPassword || 'Hai mật khẩu mới chưa giống nhau.',
        })}
      />

      {errors.root && (
        <p role="alert" className="text-red-700">
          {errors.root.message}
        </p>
      )}
      {message && (
        <p role="status" className="text-brand-dark">
          {message}
        </p>
      )}

      <button
        type="submit"
        disabled={isSubmitting}
        className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:opacity-60"
      >
        {isSubmitting ? 'Đang lưu...' : hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu'}
      </button>
    </form>
  )
}
