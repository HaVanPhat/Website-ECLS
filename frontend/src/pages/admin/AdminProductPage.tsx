import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { getAdminProduct } from '../../api.ts'
import ProductCreateForm from '../../components/admin/ProductCreateForm.tsx'
import ProductImageForm from '../../components/admin/ProductImageForm.tsx'
import ProductInfoForm from '../../components/admin/ProductInfoForm.tsx'
import VariantList from '../../components/admin/VariantList.tsx'

// Địa chỉ /admin/products/new không có id thì hiện form thêm, có id thì hiện các phần để sửa.
export default function AdminProductPage() {
  const { id } = useParams()
  const productQuery = useQuery({
    queryKey: ['admin-product', id],
    queryFn: () => getAdminProduct(id!),
    enabled: id !== undefined,
  })
  const product = productQuery.data

  return (
    <>
      <title>{id ? 'Sửa sản phẩm | ECLS' : 'Thêm sản phẩm | ECLS'}</title>
      <Link to="/admin/products" className="text-brand-dark underline">
        Về danh sách sản phẩm
      </Link>
      <h1 className="mt-3 mb-4 text-2xl font-bold wrap-anywhere">{id ? product?.name : 'Thêm sản phẩm'}</h1>

      {!id && <ProductCreateForm />}
      {id && productQuery.isPending && <p>Đang tải sản phẩm...</p>}
      {productQuery.isError && (
        <p role="alert" className="text-red-700">
          {productQuery.error.message}
        </p>
      )}
      {product && (
        // Có key để sang sản phẩm khác thì các form bắt đầu lại từ đầu.
        <div key={product.id} className="grid items-start gap-6 lg:grid-cols-2">
          <ProductInfoForm product={product} />
          <div className="space-y-6">
            <ProductImageForm product={product} />
            <VariantList product={product} />
          </div>
        </div>
      )}
    </>
  )
}
