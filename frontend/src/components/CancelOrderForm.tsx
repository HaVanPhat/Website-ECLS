import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { cancelOrder, cancelOrderByStaff } from '../api.ts'
import FormField from './FormField.tsx'

type CancelOrderFormProps = {
  orderId: number
  canCancel: boolean
  // Nhân viên hủy qua API riêng và bắt buộc nhập lý do.
  isStaff?: boolean
}

type CancelForm = {
  reason: string
}

export default function CancelOrderForm({ orderId, canCancel, isStaff = false }: CancelOrderFormProps) {
  const queryClient = useQueryClient()
  // Bấm "Hủy đơn" mới hiện form, để có thêm một bước xác nhận.
  const [isOpen, setIsOpen] = useState(false)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<CancelForm>()

  async function onSubmit(form: CancelForm) {
    try {
      if (isStaff) await cancelOrderByStaff(orderId, form.reason)
      else await cancelOrder(orderId, form.reason)
    } catch (error) {
      setError('root', { message: (error as Error).message })
    }
    // Hủy được hay không cũng tải lại đơn, vì người khác có thể vừa đổi trạng thái.
    await queryClient.invalidateQueries({ queryKey: [isStaff ? 'admin-order' : 'order'] })
  }

  const errorMessage = errors.root && (
    <p role="alert" className="text-red-700">
      {errors.root.message}
    </p>
  )

  // Đơn vừa chuyển sang "Đang giao" thì không còn nút, nhưng vẫn phải cho người bấm biết vì sao.
  if (!canCancel) return errorMessage

  if (!isOpen) {
    return (
      <button
        type="button"
        onClick={() => setIsOpen(true)}
        className="cursor-pointer rounded-md border border-red-700 bg-white px-6 py-3 font-medium text-red-700 hover:bg-red-50"
      >
        Hủy đơn
      </button>
    )
  }

  return (
    <form
      onSubmit={handleSubmit(onSubmit)}
      noValidate
      className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
    >
      <h2 className="text-lg font-semibold">Bạn muốn hủy đơn này?</h2>
      <FormField
        label={isStaff ? 'Lý do hủy' : 'Lý do hủy (không bắt buộc)'}
        error={errors.reason?.message}
        {...field('reason', {
          validate: (value) => !isStaff || value.trim() !== '' || 'Vui lòng nhập lý do hủy.',
          maxLength: { value: 500, message: 'Lý do hủy tối đa 500 ký tự.' },
        })}
      />
      {errorMessage}
      <div className="flex flex-wrap gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-red-700 px-6 py-3 font-medium text-white hover:bg-red-800 disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang hủy...' : 'Xác nhận hủy'}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={() => setIsOpen(false)}
          className="cursor-pointer rounded-md border border-gray-300 px-6 py-3 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Không hủy
        </button>
      </div>
    </form>
  )
}
