import { useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { addVariant, updateVariant } from '../../api.ts'
import type { AdminProductVariant } from '../../types.ts'
import { variantRules } from '../../variantRules.ts'
import FormField from '../FormField.tsx'

type VariantFormProps = {
  productId: number
  // Không có variant nghĩa là đang thêm phân loại mới.
  variant?: AdminProductVariant
  onClose: () => void
}

type VariantFormValues = {
  variantName: string
  price: string
  stockQuantity: string
  isHidden: boolean
  rowVersion: string
}

export default function VariantForm({ productId, variant, onClose }: VariantFormProps) {
  const queryClient = useQueryClient()
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<VariantFormValues>({
    defaultValues: {
      variantName: variant?.name ?? '',
      price: variant ? String(variant.price) : '',
      stockQuantity: variant ? String(variant.stockQuantity) : '',
      isHidden: variant?.isHidden ?? false,
      // Giữ bản lúc mở form. Trang có tự tải lại dữ liệu thì số này cũng không đổi,
      // nhờ vậy backend phát hiện được khách vừa mua làm tồn kho thay đổi.
      rowVersion: variant?.rowVersion ?? '',
    },
  })

  async function onSubmit(values: VariantFormValues) {
    const request = {
      name: values.variantName,
      price: Number(values.price),
      stockQuantity: Number(values.stockQuantity),
    }
    try {
      if (variant) {
        await updateVariant(productId, variant.id, {
          ...request,
          isHidden: values.isHidden,
          rowVersion: values.rowVersion,
        })
      } else {
        await addVariant(productId, request)
      }
      onClose()
    } catch (error) {
      setError('root', { message: (error as Error).message })
    }
    // Lỗi cũng tải lại, để bấm Hủy rồi Sửa lại thì thấy số mới nhất.
    await queryClient.invalidateQueries({ queryKey: ['admin-product'] })
  }

  return (
    <form
      onSubmit={handleSubmit(onSubmit)}
      noValidate
      className="space-y-3 rounded-md border border-brand bg-brand-light p-3"
    >
      <FormField
        label="Tên phân loại"
        error={errors.variantName?.message}
        {...field('variantName', variantRules.name)}
      />
      <div className="grid grid-cols-2 items-start gap-3">
        <FormField
          label="Giá (đồng)"
          inputMode="numeric"
          error={errors.price?.message}
          {...field('price', variantRules.price)}
        />
        <FormField
          label="Tồn kho"
          inputMode="numeric"
          error={errors.stockQuantity?.message}
          {...field('stockQuantity', variantRules.stockQuantity)}
        />
      </div>
      {variant && (
        <label className="flex items-center gap-2">
          <input type="checkbox" className="size-5" {...field('isHidden')} />
          Ẩn phân loại này
        </label>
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
          className="cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang lưu...' : 'Lưu phân loại'}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={onClose}
          className="cursor-pointer rounded-md border border-gray-300 bg-white px-4 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Hủy
        </button>
      </div>
    </form>
  )
}
