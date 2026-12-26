import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Navigate, useLocation } from 'react-router'
import { ApiError, login, register } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import FormField from '../components/FormField.tsx'
import SaveAccountPrompt from '../components/SaveAccountPrompt.tsx'

type RegisterForm = {
  fullName: string
  email: string
  password: string
}

export default function RegisterPage() {
  const location = useLocation()
  const session = useAuthStore((state) => state.session)
  const saveSession = useAuthStore((state) => state.login)
  // Tài khoản vừa tạo xong, đang chờ khách chọn có lưu trên máy này không.
  const [newAccount, setNewAccount] = useState<{ email: string; password: string } | null>(null)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterForm>()

  // Phải xét trước, vì lúc này đã đăng nhập rồi.
  if (newAccount) return <SaveAccountPrompt {...newAccount} onDone={() => setNewAccount(null)} />

  // Đăng ký xong, hoặc đã đăng nhập từ trước, thì về trang đang xem dở.
  if (session) return <Navigate to={location.state?.from ?? '/'} replace />

  async function onSubmit(form: RegisterForm) {
    try {
      await register(form.fullName, form.email, form.password)
    } catch (error) {
      // 409 là email đã có người dùng, nên báo ngay dưới ô email.
      const isEmailTaken = error instanceof ApiError && error.status === 409
      setError(isEmailTaken ? 'email' : 'root', { message: (error as Error).message })
      return
    }

    // API đăng ký không trả vé, nên đăng nhập luôn bằng thông tin vừa nhập.
    try {
      const newSession = await login(form.email, form.password)
      setNewAccount({ email: form.email, password: form.password })
      saveSession(newSession)
    } catch {
      setError('root', { message: 'Đã tạo tài khoản nhưng chưa đăng nhập được. Vui lòng sang trang Đăng nhập.' })
    }
  }

  return (
    <div className="mx-auto max-w-md rounded-lg bg-white p-6 shadow-sm">
      <title>Đăng ký | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Đăng ký tài khoản</h1>

      {/* Các điều kiện phải khớp với RegisterRequest trong backend. Backend vẫn kiểm tra lại lần nữa. */}
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        <FormField
          label="Họ tên"
          autoComplete="name"
          error={errors.fullName?.message}
          {...field('fullName', {
            // Chỉ gõ dấu cách cũng coi như chưa nhập.
            validate: (value) => value.trim() !== '' || 'Vui lòng nhập họ tên.',
            maxLength: { value: 100, message: 'Họ tên tối đa 100 ký tự.' },
          })}
        />
        <FormField
          label="Email"
          type="email"
          // "username" cho trình duyệt biết đây là tên đăng nhập, để lưu và tự điền cùng mật khẩu.
          autoComplete="username"
          error={errors.email?.message}
          {...field('email', {
            required: 'Vui lòng nhập email.',
            // Có đúng một dấu @, trước và sau đều có chữ, không có dấu cách.
            pattern: { value: /^[^\s@]+@[^\s@]+$/, message: 'Email không hợp lệ.' },
            maxLength: { value: 256, message: 'Email tối đa 256 ký tự.' },
          })}
        />
        <FormField
          label="Mật khẩu (ít nhất 8 ký tự)"
          type="password"
          autoComplete="new-password"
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

        <button
          type="submit"
          disabled={isSubmitting}
          className="w-full cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:opacity-60"
        >
          {isSubmitting ? 'Đang đăng ký...' : 'Đăng ký'}
        </button>
      </form>

      <p className="mt-4 text-center">
        Đã có tài khoản?{' '}
        <Link to="/login" state={location.state} className="text-brand-dark underline">
          Đăng nhập
        </Link>
      </p>
    </div>
  )
}
