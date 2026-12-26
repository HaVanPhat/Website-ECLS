import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { getCategories } from '../api.ts'

// Hàng nút chọn danh mục, nằm trong trang danh sách sản phẩm.
export default function CategoryNav() {
  const [searchParams] = useSearchParams()
  const selectedId = searchParams.get('categoryId') ?? ''
  const search = searchParams.get('search')
  const categoriesQuery = useQuery({ queryKey: ['categories'], queryFn: getCategories })
  const options = [{ id: '', name: 'Tất cả' }, ...(categoriesQuery.data ?? [])]

  // Đổi danh mục thì vẫn giữ từ khóa đang tìm, và quay về trang 1.
  function linkTo(categoryId: string) {
    const params = new URLSearchParams()
    if (search) params.set('search', search)
    if (categoryId) params.set('categoryId', categoryId)
    return `/?${params}`
  }

  return (
    <nav aria-label="Danh mục" className="mb-6 flex flex-wrap gap-2">
      {options.map((option) => {
        const isSelected = selectedId === String(option.id)
        return (
          <Link
            key={option.id}
            to={linkTo(String(option.id))}
            aria-current={isSelected ? 'true' : undefined}
            className={`rounded-md border px-4 py-2 ${isSelected ? 'border-brand bg-brand text-white' : 'border-gray-300 bg-white hover:border-brand'}`}
          >
            {option.name}
          </Link>
        )
      })}
    </nav>
  )
}
