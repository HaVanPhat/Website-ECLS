import { useQuery } from '@tanstack/react-query'
import { Link, useLocation, useSearchParams } from 'react-router'
import { getCategories } from '../api.ts'

export default function CategoryNav() {
  const { pathname } = useLocation()
  const [searchParams] = useSearchParams()
  const selectedId = searchParams.get('categoryId')
  const categoriesQuery = useQuery({ queryKey: ['categories'], queryFn: getCategories })

  function linkClass(isSelected: boolean) {
    return `px-4 py-3 whitespace-nowrap hover:bg-brand-dark ${isSelected ? 'bg-brand-dark font-semibold' : ''}`
  }

  return (
    <nav aria-label="Danh mục" className="bg-brand text-white">
      <div className="mx-auto flex max-w-6xl overflow-x-auto">
        <Link to="/" className={linkClass(pathname === '/' && !selectedId)}>
          Tất cả
        </Link>
        {categoriesQuery.data?.map((category) => (
          <Link
            key={category.id}
            to={`/?categoryId=${category.id}`}
            className={linkClass(selectedId === String(category.id))}
          >
            {category.name}
          </Link>
        ))}
      </div>
    </nav>
  )
}
