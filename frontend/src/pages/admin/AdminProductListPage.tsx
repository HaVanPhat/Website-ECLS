import { useQuery } from '@tanstack/react-query'
import { Link, useLocation, useSearchParams } from 'react-router'
import { getAdminProducts, getCategories } from '../../api.ts'
import AdminFilter from '../../components/admin/AdminFilter.tsx'
import Pagination from '../../components/Pagination.tsx'
import ProductImage from '../../components/ProductImage.tsx'
import { formatPriceRange } from '../../format.ts'

export default function AdminProductListPage() {
  // Có tên khi vừa lưu xong một sản phẩm rồi được chuyển về đây.
  const savedName: string | undefined = useLocation().state?.savedName
  const [searchParams] = useSearchParams()
  const categoryId = searchParams.get('categoryId') ?? ''
  const search = searchParams.get('search') ?? ''
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  const categoriesQuery = useQuery({ queryKey: ['categories'], queryFn: getCategories })
  const productsQuery = useQuery({
    queryKey: ['admin-products', categoryId, search, page],
    queryFn: () => getAdminProducts(categoryId, search, page),
  })

  return (
    <>
      <title>Quản lý sản phẩm | ECLS</title>
      {/* Tiêu đề đứng riêng một dòng như các trang quản trị khác. Đặt cạnh nút thì tiêu đề bị đẩy xuống. */}
      <h1 className="mb-4 text-2xl font-bold">Sản phẩm</h1>
      <Link
        to="/admin/products/new"
        className="mb-4 inline-block rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
      >
        Thêm sản phẩm
      </Link>
      {savedName && (
        <p role="status" className="mb-4 wrap-anywhere">
          Đã lưu "{savedName}".
        </p>
      )}
      <AdminFilter
        selects={[
          {
            name: 'categoryId',
            label: 'Lọc theo danh mục',
            allLabel: 'Mọi danh mục',
            options: (categoriesQuery.data ?? []).map((category) => ({
              value: String(category.id),
              label: category.name,
            })),
          },
        ]}
        searchLabel="Tìm theo tên sản phẩm"
      />

      {productsQuery.isPending && <p>Đang tải sản phẩm...</p>}
      {productsQuery.isError && (
        <p role="alert" className="text-red-700">
          {productsQuery.error.message}
        </p>
      )}
      {productsQuery.data?.items.length === 0 && <p>Không có sản phẩm nào phù hợp.</p>}

      {productsQuery.data && productsQuery.data.items.length > 0 && (
        <>
          <div className="overflow-x-auto rounded-lg bg-white shadow-sm">
            <table className="w-full text-left">
              <thead className="border-b border-gray-200 bg-gray-50 text-sm whitespace-nowrap">
                <tr>
                  <th className="px-4 py-3">Ảnh</th>
                  <th className="px-4 py-3">Sản phẩm</th>
                  <th className="px-4 py-3">Danh mục</th>
                  <th className="px-4 py-3 text-right">Giá</th>
                  <th className="px-4 py-3 text-right">Tồn kho</th>
                  <th className="px-4 py-3">Hiển thị</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-200">
                {productsQuery.data.items.map((product) => (
                  <tr key={product.id} className="hover:bg-brand-light">
                    <td className="px-4 py-3">
                      <div className="w-24 text-xs">
                        <ProductImage imageUrl={product.imageUrl} name={product.name} />
                      </div>
                    </td>
                    <td className="min-w-48 px-4 py-3">
                      <Link
                        to={`/admin/products/${product.id}`}
                        className="font-semibold wrap-anywhere text-brand-dark underline"
                      >
                        {product.name}
                      </Link>
                      <p className="text-sm text-gray-600">{product.variantCount} phân loại</p>
                    </td>
                    <td className="px-4 py-3">{product.categoryName}</td>
                    <td className="px-4 py-3 text-right whitespace-nowrap">
                      {formatPriceRange(product.minPrice, product.maxPrice)}
                    </td>
                    <td className="px-4 py-3 text-right whitespace-nowrap">
                      {product.totalStock > 0 ? (
                        `${product.totalStock.toLocaleString('vi-VN')} ${product.unit}`
                      ) : (
                        <span className="font-semibold text-red-700">Hết hàng</span>
                      )}
                    </td>
                    <td className="px-4 py-3 whitespace-nowrap">{product.isHidden ? 'Đang ẩn' : 'Đang bán'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={productsQuery.data.page} totalPages={productsQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
