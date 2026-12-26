import { useQuery } from '@tanstack/react-query'
import { useFormContext } from 'react-hook-form'
import { getCategories } from '../../api.ts'
import type { ProductInfoForm } from '../../productForm.ts'
import FormField from '../FormField.tsx'

// Kiểm tra ô bắt buộc nhập: chỉ có khoảng trắng cũng coi như bỏ trống.
function required(message: string) {
  return (value: string) => value.trim() !== '' || message
}

// Các ô thông tin chung, dùng cho cả form thêm và form sửa sản phẩm.
export default function ProductInfoFields() {
  const {
    register: field,
    formState: { errors },
  } = useFormContext<ProductInfoForm>()
  const categoriesQuery = useQuery({ queryKey: ['categories'], queryFn: getCategories })

  return (
    <>
      <FormField
        label="Tên sản phẩm"
        error={errors.name?.message}
        {...field('name', {
          validate: required('Vui lòng nhập tên sản phẩm.'),
          maxLength: { value: 200, message: 'Tên sản phẩm tối đa 200 ký tự.' },
        })}
      />
      <div>
        <label htmlFor="categoryId" className="mb-1 block font-medium">
          Danh mục
        </label>
        {/* key đổi khi danh sách tải xong, để ô chọn hiện đúng danh mục đang có của sản phẩm. */}
        <select
          key={categoriesQuery.data ? 'loaded' : 'loading'}
          id="categoryId"
          aria-invalid={errors.categoryId ? true : undefined}
          aria-describedby={errors.categoryId ? 'categoryId-error' : undefined}
          className={`w-full rounded-md border bg-white px-3 py-2 ${errors.categoryId ? 'border-red-700' : 'border-gray-300'}`}
          {...field('categoryId', { required: 'Vui lòng chọn danh mục.' })}
        >
          <option value="">Chọn danh mục</option>
          {categoriesQuery.data?.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
        {(errors.categoryId ?? categoriesQuery.error) && (
          <p id="categoryId-error" className="mt-1 text-sm text-red-700">
            {(errors.categoryId ?? categoriesQuery.error)?.message}
          </p>
        )}
      </div>
      <FormField
        label="Cơ sở sản xuất"
        error={errors.producerName?.message}
        {...field('producerName', {
          validate: required('Vui lòng nhập cơ sở sản xuất.'),
          maxLength: { value: 200, message: 'Cơ sở sản xuất tối đa 200 ký tự.' },
        })}
      />
      <FormField
        label="Đơn vị tính"
        placeholder="gói, hộp, chai..."
        error={errors.unit?.message}
        {...field('unit', {
          validate: required('Vui lòng nhập đơn vị tính.'),
          maxLength: { value: 20, message: 'Đơn vị tính tối đa 20 ký tự.' },
        })}
      />
      <div>
        <label htmlFor="description" className="mb-1 block font-medium">
          Mô tả (không bắt buộc)
        </label>
        <textarea
          id="description"
          rows={5}
          aria-invalid={errors.description ? true : undefined}
          aria-describedby={errors.description ? 'description-error' : undefined}
          className={`w-full rounded-md border px-3 py-2 ${errors.description ? 'border-red-700' : 'border-gray-300'}`}
          {...field('description', { maxLength: { value: 5000, message: 'Mô tả tối đa 5000 ký tự.' } })}
        />
        {errors.description && (
          <p id="description-error" className="mt-1 text-sm text-red-700">
            {errors.description.message}
          </p>
        )}
      </div>
    </>
  )
}
