import { useForm } from 'react-hook-form'
import { loginWithGoogle } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import FormField from './FormField.tsx'

type GoogleLinkFormProps = {
  idToken: string
  onCancel: () => void
}

// Hiện khi email Google trùng một tài khoản đã có. Nhập đúng mật khẩu một lần thì hai bên được liên kết.
export default function GoogleLinkForm({ idToken, onCancel }: GoogleLinkFormProps) {
  const saveSession = useAuthStore((state) => state.login)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<{ linkPassword: string }>()

  async function onSubmit(form: { linkPassword: string }) {
    try {
      saveSession(await loginWithGoogle(idToken, form.linkPassword))
    } catch (error) {
      setError('linkPassword', { message: (error as Error).message })
    }
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      <p>
        Email Google này đã có tài khoản trên web. Nhập mật khẩu của tài khoản đó để liên kết, lần sau bạn chỉ cần bấm
        nút Google.
      </p>
      <FormField
        label="Mật khẩu của tài khoản đã có"
        type="password"
        autoComplete="current-password"
        autoFocus
        error={errors.linkPassword?.message}
        {...field('linkPassword', { required: 'Vui lòng nhập mật khẩu.' })}
      />
      <div className="flex flex-wrap gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:opacity-60"
        >
          {isSubmitting ? 'Đang liên kết...' : 'Liên kết và đăng nhập'}
        </button>
        <button type="button" onClick={onCancel} className="cursor-pointer py-2 text-brand-dark underline">
          Quay lại
        </button>
      </div>
    </form>
  )
}
