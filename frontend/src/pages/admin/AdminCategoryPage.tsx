import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getCategories } from '../../api.ts'
import CategoryForm from '../../components/admin/CategoryForm.tsx'
import CategoryItem from '../../components/admin/CategoryItem.tsx'

export default function AdminCategoryPage() {
  // Mỗi lúc chỉ mở một form: 'new' là thêm mới, số là mã danh mục đang sửa, null là không mở.
  const [editing, setEditing] = useState<number | 'new' | null>(null)
  const categoriesQuery = useQuery({ queryKey: ['categories'], queryFn: getCategories })

  const closeForm = () => setEditing(null)

  return (
    <>
      <title>Quản lý danh mục | ECLS</title>
      <h1 className="mb-2 text-2xl font-bold">Danh mục</h1>
      <p className="mb-4 text-gray-600">Chỉ xóa được danh mục chưa có sản phẩm.</p>

      {categoriesQuery.isPending && <p>Đang tải danh mục...</p>}
      {categoriesQuery.isError && (
        <p role="alert" className="text-red-700">
          {categoriesQuery.error.message}
        </p>
      )}

      {categoriesQuery.data && (
        <div className="space-y-3">
          {editing === 'new' ? (
            <CategoryForm onClose={closeForm} />
          ) : (
            <button
              type="button"
              onClick={() => setEditing('new')}
              className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
            >
              Thêm danh mục
            </button>
          )}
          <ul className="space-y-3">
            {categoriesQuery.data.map((category) =>
              editing === category.id ? (
                <li key={category.id}>
                  <CategoryForm category={category} onClose={closeForm} />
                </li>
              ) : (
                <CategoryItem key={category.id} category={category} onEdit={() => setEditing(category.id)} />
              ),
            )}
          </ul>
        </div>
      )}
    </>
  )
}
