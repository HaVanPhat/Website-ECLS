import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { updateProfile } from '../api.ts'
import { useAuthStore, useIsStaff } from '../authStore.ts'
import type { Profile, SaveProfileRequest } from '../types.ts'
import FormField from './FormField.tsx'

type ProfileFormProps = {
  profile: Profile
}

// Form sửa họ tên, giới thiệu và chọn có hiện sản phẩm đã mua không, ở mục Cài đặt của trang cá nhân.
export default function ProfileForm({ profile }: ProfileFormProps) {
  const queryClient = useQueryClient()
  const userId = useAuthStore((state) => state.session?.user.id)
  const isStaff = useIsStaff()
  const setFullName = useAuthStore((state) => state.setFullName)
  const {
    register: field,
    handleSubmit,
    formState: { errors },
  } = useForm<SaveProfileRequest>({
    defaultValues: { fullName: profile.fullName, bio: profile.bio ?? '', showPurchases: profile.showPurchases },
  })

  const save = useMutation({
    mutationFn: updateProfile,
    onSuccess: (_, form) => {
      // Backend cũng bỏ dấu cách thừa ở hai đầu, nên header hiện đúng tên đã lưu.
      setFullName(form.fullName.trim())
      return queryClient.invalidateQueries({ queryKey: ['profile'] })
    },
  })

  return (
    <form
      onSubmit={handleSubmit((form) => save.mutate(form))}
      // Sửa tiếp thì câu "Đã lưu" của lần trước không còn đúng nữa.
      onChange={() => save.reset()}
      noValidate
      className="space-y-4"
    >
      <FormField
        label="Họ tên"
        autoComplete="name"
        error={errors.fullName?.message}
        {...field('fullName', {
          validate: (value) => value.trim() !== '' || 'Vui lòng nhập họ tên.',
          maxLength: { value: 100, message: 'Họ tên tối đa 100 ký tự.' },
        })}
      />
      <div>
        <label htmlFor="bio" className="mb-1 block font-medium">
          Giới thiệu (không bắt buộc, tối đa 300 ký tự)
        </label>
        <textarea
          id="bio"
          rows={4}
          aria-invalid={errors.bio ? true : undefined}
          aria-describedby={errors.bio ? 'bio-error' : undefined}
          className={`w-full rounded-md border px-3 py-2 ${errors.bio ? 'border-red-700' : 'border-gray-300'}`}
          {...field('bio', { maxLength: { value: 300, message: 'Giới thiệu tối đa 300 ký tự.' } })}
        />
        {errors.bio && (
          <p id="bio-error" className="mt-1 text-sm text-red-700">
            {errors.bio.message}
          </p>
        )}
      </div>

      {/* Nhân viên không mua hàng và không có trang cho khách xem, nên không cần ô này. */}
      {!isStaff && (
        <div>
          <label className="flex w-fit cursor-pointer items-start gap-2">
            <input
              type="checkbox"
              aria-describedby="show-purchases-note"
              className="mt-0.5 size-5 shrink-0"
              {...field('showPurchases')}
            />
            Cho người khác xem sản phẩm tôi đã mua
          </label>
          <p id="show-purchases-note" className="mt-1 text-sm text-gray-600">
            Chỉ hiện tên, ảnh sản phẩm và ngày mua của đơn đã hoàn thành. Không hiện số tiền, địa chỉ hay email.{' '}
            <Link to={`/users/${userId}`} className="text-brand-dark underline">
              Xem trang của tôi như người khác thấy
            </Link>
          </p>
        </div>
      )}

      {save.isError && (
        <p role="alert" className="text-red-700">
          {save.error.message}
        </p>
      )}
      {save.isSuccess && (
        <p role="status" className="text-brand-dark">
          Đã lưu thông tin.
        </p>
      )}

      <button
        type="submit"
        disabled={save.isPending}
        className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:opacity-60"
      >
        {save.isPending ? 'Đang lưu...' : 'Lưu thông tin'}
      </button>
    </form>
  )
}
