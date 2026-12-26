import { FormProvider, useFieldArray, useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { createProduct } from '../../api.ts'
import { toProductRequest, type ProductInfoForm } from '../../productForm.ts'
import { variantRules } from '../../variantRules.ts'
import FormField from '../FormField.tsx'
import ProductInfoFields from './ProductInfoFields.tsx'

type CreateForm = ProductInfoForm & {
  // Ô nhập luôn cho ra chữ, khi gửi mới đổi sang số.
  variants: { name: string; price: string; stockQuantity: string }[]
}

export default function ProductCreateForm() {
  const navigate = useNavigate()
  const form = useForm<CreateForm>({
    defaultValues: {
      categoryId: '',
      name: '',
      description: '',
      producerName: '',
      unit: '',
      // Sản phẩm không chia loại thì giữ nguyên một dòng "Mặc định" này.
      variants: [{ name: 'Mặc định', price: '', stockQuantity: '' }],
    },
  })
  const { errors, isSubmitting } = form.formState
  // useFieldArray lo danh sách ô thêm bớt được, ở đây là các phân loại.
  const { fields, append, remove } = useFieldArray({ control: form.control, name: 'variants' })

  async function onSubmit(values: CreateForm) {
    try {
      const product = await createProduct({
        ...toProductRequest(values),
        variants: values.variants.map((variant) => ({
          name: variant.name,
          price: Number(variant.price),
          stockQuantity: Number(variant.stockQuantity),
        })),
      })
      // Tạo xong thì sang trang sửa để thêm ảnh. replace để bấm Quay lại không về form đã gửi.
      navigate(`/admin/products/${product.id}`, { replace: true })
    } catch (error) {
      form.setError('root', { message: (error as Error).message })
    }
  }

  return (
    <FormProvider {...form}>
      <form
        onSubmit={form.handleSubmit(onSubmit)}
        noValidate
        className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
      >
        <ProductInfoFields />

        <h2 className="text-lg font-semibold">Phân loại, giá và tồn kho</h2>
        <p className="text-sm text-gray-600">
          Ví dụ 100g, 500g. Sản phẩm không chia loại thì giữ nguyên một dòng "Mặc định".
        </p>
        {fields.map((item, index) => (
          <div key={item.id} className="grid items-start gap-3 rounded-md border border-gray-200 p-3 md:grid-cols-4">
            <FormField
              label="Tên phân loại"
              error={errors.variants?.[index]?.name?.message}
              {...form.register(`variants.${index}.name`, variantRules.name)}
            />
            <FormField
              label="Giá (đồng)"
              inputMode="numeric"
              error={errors.variants?.[index]?.price?.message}
              {...form.register(`variants.${index}.price`, variantRules.price)}
            />
            <FormField
              label="Tồn kho"
              inputMode="numeric"
              error={errors.variants?.[index]?.stockQuantity?.message}
              {...form.register(`variants.${index}.stockQuantity`, variantRules.stockQuantity)}
            />
            {/* Phải còn ít nhất một phân loại. */}
            {fields.length > 1 && (
              <button
                type="button"
                onClick={() => remove(index)}
                className="cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand md:mt-7"
              >
                Bỏ dòng này
              </button>
            )}
          </div>
        ))}
        <button
          type="button"
          onClick={() => append({ name: '', price: '', stockQuantity: '' })}
          className="cursor-pointer rounded-md border border-brand px-4 py-2 text-brand-dark hover:bg-brand-light"
        >
          Thêm phân loại
        </button>

        {errors.root && (
          <p role="alert" className="text-red-700">
            {errors.root.message}
          </p>
        )}
        <div>
          <button
            type="submit"
            disabled={isSubmitting}
            className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
          >
            {isSubmitting ? 'Đang lưu...' : 'Tạo sản phẩm'}
          </button>
          <p className="mt-2 text-sm text-gray-600">Tạo xong thì thêm được ảnh ở trang tiếp theo.</p>
        </div>
      </form>
    </FormProvider>
  )
}
