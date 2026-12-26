import { useForm } from 'react-hook-form'
import { Link, Navigate, useLocation } from 'react-router'
import { login } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import FormField from '../components/FormField.tsx'
import GoogleLogin from '../components/GoogleLogin.tsx'
import { askBrowserToSavePassword, forgetEmail, getRememberedEmail, rememberEmail } from '../savedAccount.ts'

type LoginForm = {
  email: string
  password: string
  remember: boolean
}

export default function LoginPage() {
  const location = useLocation()
  const session = useAuthStore((state) => state.session)
  const saveSession = useAuthStore((state) => state.login)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({
    // Lần trước có tích "Nhớ tài khoản" thì điền sẵn email và tích sẵn ô này.
    defaultValues: { email: getRememberedEmail(), remember: getRememberedEmail() !== '' },
  })

  // Đăng nhập xong, hoặc đã đăng nhập từ trước, thì về trang đang xem dở.
  if (session) return <Navigate to={location.state?.from ?? '/'} replace />

  async function onSubmit(form: LoginForm) {
    try {
      const newSession = await login(form.email, form.password)
      if (form.remember) {
        rememberEmail(form.email)
        askBrowserToSavePassword(form.email, form.password)
      } else {
        forgetEmail()
      }
      saveSession(newSession)
    } catch (error) {
      // "root" là lỗi chung của cả form, không thuộc riêng ô nào.
      setError('root', { message: (error as Error).message })
    }
  }

  return (
    <div className="mx-auto max-w-md rounded-lg bg-white p-6 shadow-sm">
      <title>Đăng nhập | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Đăng nhập</h1>

      {/* noValidate tắt câu báo lỗi có sẵn của trình duyệt, để dùng câu tiếng Việt bên dưới. */}
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
        <FormField
          label="Email"
          type="email"
          // "username" cho trình duyệt biết đây là tên đăng nhập, để lưu và tự điền cùng mật khẩu.
          autoComplete="username"
          error={errors.email?.message}
          {...field('email', { required: 'Vui lòng nhập email.' })}
        />
        <FormField
          label="Mật khẩu"
          type="password"
          autoComplete="current-password"
          error={errors.password?.message}
          {...field('password', { required: 'Vui lòng nhập mật khẩu.' })}
        />

        <label className="flex w-fit cursor-pointer items-center gap-2">
          <input type="checkbox" className="size-5" {...field('remember')} />
          Nhớ tài khoản
        </label>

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
          {isSubmitting ? 'Đang đăng nhập...' : 'Đăng nhập'}
        </button>
      </form>

      <GoogleLogin />

      <p className="mt-4 text-center">
        Chưa có tài khoản?{' '}
        <Link to="/register" state={location.state} className="text-brand-dark underline">
          Đăng ký
        </Link>
      </p>
    </div>
  )
}
