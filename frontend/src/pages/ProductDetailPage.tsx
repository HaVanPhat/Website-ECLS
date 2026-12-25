import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { getProduct } from '../api.ts'
import ProductImage from '../components/ProductImage.tsx'
import { formatPrice } from '../format.ts'

export default function ProductDetailPage() {
  // Lấy phần :id trên địa chỉ, ví dụ /products/3 thì id là "3".
  const { id = '' } = useParams()
  // null nghĩa là khách chưa bấm chọn phân loại nào.
  const [selectedVariantId, setSelectedVariantId] = useState<number | null>(null)
  const productQuery = useQuery({ queryKey: ['product', id], queryFn: () => getProduct(id) })

  if (productQuery.isPending) return <p>Đang tải sản phẩm...</p>

  if (productQuery.isError) {
    return (
      <>
        <p role="alert" className="mb-4 text-red-700">
          {productQuery.error.message}
        </p>
        <Link to="/" className="text-brand-dark underline">
          Về trang sản phẩm
        </Link>
      </>
    )
  }

  const product = productQuery.data
  // Khách chưa chọn thì chọn sẵn phân loại đầu tiên còn hàng.
  const selectedVariant =
    product.variants.find((variant) => variant.id === selectedVariantId) ??
    product.variants.find((variant) => variant.stockQuantity > 0) ??
    product.variants[0]
  const inStock = selectedVariant.stockQuantity > 0

  return (
    <>
      <title>{`${product.name} | ECLS`}</title>
      <div className="grid gap-6 rounded-lg bg-white p-4 shadow-sm md:grid-cols-2 md:p-6">
        <ProductImage imageUrl={product.imageUrl} name={product.name} />

        <div>
          <Link to={`/?categoryId=${product.categoryId}`} className="text-sm text-brand-dark underline">
            {product.categoryName}
          </Link>
          <h1 className="mt-1 text-2xl font-bold">{product.name}</h1>
          <p className="text-gray-600">Cơ sở sản xuất: {product.producerName}</p>

          <p className="mt-4 text-2xl font-semibold text-brand-dark">
            {formatPrice(selectedVariant.price)}
            <span className="text-base font-normal text-gray-600"> / {product.unit}</span>
          </p>

          <h2 className="mt-4 mb-2 font-medium">Phân loại</h2>
          <div className="flex flex-wrap gap-2">
            {product.variants.map((variant) => {
              const isSelected = variant.id === selectedVariant.id
              return (
                <button
                  key={variant.id}
                  type="button"
                  aria-pressed={isSelected}
                  onClick={() => setSelectedVariantId(variant.id)}
                  className={`cursor-pointer rounded-md border px-4 py-2 ${isSelected ? 'border-brand bg-brand-light font-semibold text-brand-dark' : 'border-gray-300 hover:border-brand'}`}
                >
                  {variant.name}
                </button>
              )
            })}
          </div>

          <p className={`mt-4 ${inStock ? 'text-gray-700' : 'font-medium text-red-700'}`}>
            {inStock ? `Còn ${selectedVariant.stockQuantity} ${product.unit}` : 'Hết hàng'}
          </p>

          {/* Giữ chỗ, làm thật cùng chức năng giỏ hàng. */}
          <button
            type="button"
            disabled
            title="Sắp có"
            className="mt-4 w-full rounded-md bg-brand px-6 py-3 font-medium text-white disabled:opacity-60"
          >
            Thêm vào giỏ
          </button>

          {product.description && (
            <>
              <h2 className="mt-6 mb-2 font-medium">Mô tả</h2>
              {/* whitespace-pre-line giữ lại chỗ xuống dòng mà nhân viên đã nhập. */}
              <p className="whitespace-pre-line text-gray-700">{product.description}</p>
            </>
          )}
        </div>
      </div>
    </>
  )
}
