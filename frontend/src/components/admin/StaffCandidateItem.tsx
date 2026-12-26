import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { promoteToStaff } from '../../api.ts'
import type { StaffCandidate } from '../../types.ts'
import FormField from '../FormField.tsx'

type StaffCandidateItemProps = {
  candidate: StaffCandidate
  onPromoted: (candidate: StaffCandidate) => void
}

const buttonClass =
  'cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

// Một khách trong kết quả tìm. Bấm "Chọn" thì hỏi lại, và hỏi mật khẩu nếu tài khoản chưa có.
export default function StaffCandidateItem({ candidate, onPromoted }: StaffCandidateItemProps) {
  const queryClient = useQueryClient()
  const [isConfirming, setIsConfirming] = useState(false)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<{ password: string }>()

  async function onSubmit({ password }: { password?: string }) {
    try {
      await promoteToStaff(candidate.id, password)
    } catch (error) {
      setError('root', { message: (error as Error).message })
      return
    }
    await queryClient.invalidateQueries({ queryKey: ['admin-staff'] })
    onPromoted(candidate)
  }

  return (
    <li className="py-3">
      <div className="flex flex-wrap items-center gap-2">
        <div className="mr-auto wrap-anywhere">
          <p className="font-semibold">{candidate.fullName}</p>
          <p className="text-sm text-gray-600">{candidate.email}</p>
        </div>
        {!isConfirming && (
          <button
            type="button"
            aria-label={`Chọn ${candidate.fullName}`}
            onClick={() => setIsConfirming(true)}
            className={buttonClass}
          >
            Chọn
          </button>
        )}
      </div>

      {isConfirming && (
        <form onSubmit={handleSubmit(onSubmit)} noValidate autoComplete="off" className="mt-3 space-y-3">
          <p>
            Người này sẽ quản lý được đơn hàng và sản phẩm, phải đăng nhập lại và không mua hàng bằng tài khoản này nữa.
          </p>
          {!candidate.hasPassword && (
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
              className="cursor-pointer rounded-md bg-brand px-3 py-2 text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
            >
              Xác nhận đưa lên
            </button>
            <button
              type="button"
              disabled={isSubmitting}
              onClick={() => setIsConfirming(false)}
              className={buttonClass}
            >
              Thôi
            </button>
          </div>
        </form>
      )}
    </li>
  )
}
