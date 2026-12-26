import { useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { getProducts } from '../api.ts'
import CategoryNav from '../components/CategoryNav.tsx'
import Pagination from '../components/Pagination.tsx'
import ProductCard from '../components/ProductCard.tsx'

export default function ProductListPage() {
  // Điều kiện xem nằm trên địa chỉ, nhờ vậy tải lại trang hay gửi link cho người khác vẫn đúng.
  const [searchParams] = useSearchParams()
  const categoryId = searchParams.get('categoryId') ?? ''
  const search = searchParams.get('search') ?? ''
  // Địa chỉ có thể bị gõ sai, ví dụ ?page=abc, khi đó coi như trang 1.
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  // queryKey là tên của dữ liệu. Danh mục, từ khóa hoặc số trang đổi thì tự tải lại.
  const productsQuery = useQuery({
    queryKey: ['products', categoryId, search, page],
    queryFn: () => getProducts(categoryId, search, page),
  })

  return (
    <>
      <title>Sản phẩm | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">{search ? `Kết quả tìm "${search}"` : 'Sản phẩm'}</h1>
      <CategoryNav />

      {productsQuery.isPending && <p>Đang tải sản phẩm...</p>}
      {productsQuery.isError && (
        <p role="alert" className="text-red-700">
          {productsQuery.error.message}
        </p>
      )}
      {productsQuery.data?.items.length === 0 && <p>Không có sản phẩm nào phù hợp.</p>}

      {productsQuery.data && (
        <>
          <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-4">
            {productsQuery.data.items.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
          <Pagination page={productsQuery.data.page} totalPages={productsQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
