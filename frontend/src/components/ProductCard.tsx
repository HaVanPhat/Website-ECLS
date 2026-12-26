import { Link } from 'react-router'
import { useIsStaff } from '../authStore.ts'
import { formatPriceRange } from '../format.ts'
import type { ProductListItem } from '../types.ts'
import ProductImage from './ProductImage.tsx'

type ProductCardProps = {
  product: ProductListItem
}

export default function ProductCard({ product }: ProductCardProps) {
  const isStaff = useIsStaff()

  return (
    <Link
      to={`/products/${product.id}`}
      className="flex flex-col rounded-lg bg-white p-3 shadow-sm hover:shadow-md"
    >
      <ProductImage imageUrl={product.imageUrl} name={product.name} />
      <h2 className="mt-3 font-semibold">{product.name}</h2>
      <p className="text-sm text-gray-600">{product.producerName}</p>
      <p className="mt-1 mb-3 font-medium text-brand-dark">
        {formatPriceRange(product.minPrice, product.maxPrice)}
      </p>
      {/* mt-auto đẩy dòng này xuống đáy, để các ô cạnh nhau thẳng hàng. */}
      <span
        className={`mt-auto rounded-md py-2 text-center font-medium ${product.inStock ? 'bg-brand text-white' : 'bg-gray-200 text-gray-600'}`}
      >
        {!product.inStock ? 'Hết hàng' : isStaff ? 'Xem chi tiết' : 'Chọn mua'}
      </span>
    </Link>
  )
}
