import { useQueryClient } from '@tanstack/react-query'
import { FormProvider, useForm } from 'react-hook-form'
import { createAddress, updateAddress } from '../api.ts'
import { toSaveRequest, type ReceiverForm } from '../receiverForm.ts'
import type { Address } from '../types.ts'
import ReceiverFields from './ReceiverFields.tsx'

type AddressFormProps = {
  // Không có address nghĩa là đang thêm địa chỉ mới.
  address?: Address
  onClose: () => void
}

export default function AddressForm({ address, onClose }: AddressFormProps) {
  const queryClient = useQueryClient()
  const form = useForm<ReceiverForm>({
    defaultValues: {
      receiverName: address?.receiverName ?? '',
      receiverPhone: address?.receiverPhone ?? '',
      receiverAddress: address?.receiverAddress ?? '',
      addressDetail: '',
      latitude: address?.latitude ?? null,
      longitude: address?.longitude ?? null,
    },
  })
  const { errors, isSubmitting } = form.formState

  async function onSubmit(values: ReceiverForm) {
    const request = toSaveRequest(values)
    try {
      if (address) await updateAddress(address.id, request)
      else await createAddress(request)
    } catch (error) {
      form.setError('root', { message: (error as Error).message })
      return
    }
    await queryClient.invalidateQueries({ queryKey: ['addresses'] })
    onClose()
  }

  return (
    <FormProvider {...form}>
      <form
        onSubmit={form.handleSubmit(onSubmit)}
        noValidate
        className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
      >
        <h2 className="text-lg font-semibold">{address ? 'Sửa địa chỉ' : 'Thêm địa chỉ mới'}</h2>
        <ReceiverFields />
        {errors.root && (
          <p role="alert" className="text-red-700">
            {errors.root.message}
          </p>
        )}
        <div className="flex flex-wrap gap-3">
          <button
            type="submit"
            disabled={isSubmitting}
            className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
          >
            {isSubmitting ? 'Đang lưu...' : 'Lưu địa chỉ'}
          </button>
          <button
            type="button"
            disabled={isSubmitting}
            onClick={onClose}
            className="cursor-pointer rounded-md border border-gray-300 px-6 py-3 hover:border-brand disabled:cursor-default disabled:opacity-60"
          >
            Hủy
          </button>
        </div>
      </form>
    </FormProvider>
  )
}
