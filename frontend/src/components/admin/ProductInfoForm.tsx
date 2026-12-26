import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { updateProduct } from '../../api.ts'
import { toProductRequest, type ProductInfoForm as InfoForm } from '../../productForm.ts'
import type { AdminProductDetail } from '../../types.ts'
import ProductInfoFields from './ProductInfoFields.tsx'

type ProductInfoFormProps = {
  product: AdminProductDetail
}

// Form sửa thông tin chung và ẩn hoặc hiện sản phẩm. Giá và tồn kho sửa ở từng phân loại.
export default function ProductInfoForm({ product }: ProductInfoFormProps) {
  const queryClient = useQueryClient()
  const [isSaved, setIsSaved] = useState(false)
  const form = useForm<InfoForm & { isHidden: boolean }>({
    defaultValues: {
      categoryId: String(product.categoryId),
      name: product.name,
      description: product.description ?? '',
      producerName: product.producerName,
      unit: product.unit,
      isHidden: product.isHidden,
    },
  })
  const { errors, isSubmitting, isDirty } = form.formState

  async function onSubmit(values: InfoForm & { isHidden: boolean }) {
    try {
      await updateProduct(product.id, { ...toProductRequest(values), isHidden: values.isHidden })
    } catch (error) {
      form.setError('root', { message: (error as Error).message })
      return
    }
    // Coi giá trị vừa lưu là giá trị gốc, để biết sau đó nhân viên có sửa thêm gì không.
    form.reset(values)
    setIsSaved(true)
    await queryClient.invalidateQueries({ queryKey: ['admin-product'] })
  }

  return (
    <FormProvider {...form}>
      <form
        onSubmit={form.handleSubmit(onSubmit)}
        noValidate
        className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
      >
        <h2 className="text-lg font-semibold">Thông tin chung</h2>
        <ProductInfoFields />
        <label className="flex items-center gap-2">
          <input type="checkbox" className="size-5" {...form.register('isHidden')} />
          Ẩn sản phẩm khỏi trang bán hàng
        </label>
        {errors.root && (
          <p role="alert" className="text-red-700">
            {errors.root.message}
          </p>
        )}
        <div className="flex items-center gap-3">
          <button
            type="submit"
            disabled={isSubmitting}
            className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
          >
            {isSubmitting ? 'Đang lưu...' : 'Lưu thông tin'}
          </button>
          <p role="status">{isSaved && !isDirty && 'Đã lưu.'}</p>
        </div>
      </form>
    </FormProvider>
  )
}
