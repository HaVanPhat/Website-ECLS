import { useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { createCategory, updateCategory } from '../../api.ts'
import type { Category } from '../../types.ts'
import FormField from '../FormField.tsx'

type CategoryFormProps = {
  // Không có category nghĩa là đang thêm danh mục mới.
  category?: Category
  onClose: () => void
}

export default function CategoryForm({ category, onClose }: CategoryFormProps) {
  const queryClient = useQueryClient()
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<{ name: string }>({ defaultValues: { name: category?.name ?? '' } })

  async function onSubmit({ name }: { name: string }) {
    try {
      if (category) await updateCategory(category.id, name)
      else await createCategory(name)
    } catch (error) {
      setError('name', { message: (error as Error).message })
      return
    }
    // Tên dữ liệu này dùng chung với menu danh mục của trang bán hàng, nên menu cũng đổi theo.
    await queryClient.invalidateQueries({ queryKey: ['categories'] })
    onClose()
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3 rounded-lg bg-white p-4 shadow-sm">
      <FormField
        label={category ? 'Tên danh mục' : 'Tên danh mục mới'}
        error={errors.name?.message}
        {...field('name', {
          validate: (value) => value.trim() !== '' || 'Vui lòng nhập tên danh mục.',
          maxLength: { value: 100, message: 'Tên danh mục tối đa 100 ký tự.' },
        })}
      />
      <div className="flex gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang lưu...' : 'Lưu'}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={onClose}
          className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Hủy
        </button>
      </div>
    </form>
  )
}
