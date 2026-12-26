import { useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { ApiError, createStaff } from '../../api.ts'
import type { CreateStaffRequest } from '../../types.ts'
import FormField from '../FormField.tsx'

type StaffFormProps = {
  onCreated: (email: string) => void
  onClose: () => void
}

export default function StaffForm({ onCreated, onClose }: StaffFormProps) {
  const queryClient = useQueryClient()
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<CreateStaffRequest>()

  async function onSubmit(form: CreateStaffRequest) {
    try {
      const staff = await createStaff(form)
      onCreated(staff.email)
    } catch (error) {
      // 409 là email đã có người dùng, nên báo ngay dưới ô email.
      const isEmailTaken = error instanceof ApiError && error.status === 409
      setError(isEmailTaken ? 'email' : 'root', { message: (error as Error).message })
      return
    }
    await queryClient.invalidateQueries({ queryKey: ['admin-accounts'] })
  }

  return (
    <form
      onSubmit={handleSubmit(onSubmit)}
      noValidate
      autoComplete="off"
      className="max-w-xl space-y-4 rounded-lg bg-white p-4 shadow-sm"
    >
      {/* Các điều kiện giống form đăng ký của khách. Backend vẫn kiểm tra lại lần nữa. */}
      <FormField
        label="Họ tên"
        error={errors.fullName?.message}
        {...field('fullName', {
          validate: (value) => value.trim() !== '' || 'Vui lòng nhập họ tên.',
          maxLength: { value: 100, message: 'Họ tên tối đa 100 ký tự.' },
        })}
      />
      <FormField
        label="Email"
        type="email"
        error={errors.email?.message}
        {...field('email', {
          required: 'Vui lòng nhập email.',
          pattern: { value: /^[^\s@]+@[^\s@]+$/, message: 'Email không hợp lệ.' },
          maxLength: { value: 256, message: 'Email tối đa 256 ký tự.' },
        })}
      />
      {/* Để hiện chữ chứ không che, vì quản trị viên phải đọc lại đúng mật khẩu này cho nhân viên. */}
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

      {errors.root && (
        <p role="alert" className="text-red-700">
          {errors.root.message}
        </p>
      )}

      <div className="flex gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang tạo...' : 'Tạo tài khoản'}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={onClose}
          className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Hủy
        </button>
      </div>
    </form>
  )
}
