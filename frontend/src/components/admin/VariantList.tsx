import { useState } from 'react'
import { formatPrice } from '../../format.ts'
import type { AdminProductDetail } from '../../types.ts'
import VariantForm from './VariantForm.tsx'

type VariantListProps = {
  product: AdminProductDetail
}

const buttonClass = 'cursor-pointer rounded-md border border-gray-300 bg-white px-3 py-2 hover:border-brand'

export default function VariantList({ product }: VariantListProps) {
  // Mỗi lúc chỉ mở một form: 'new' là thêm mới, số là mã phân loại đang sửa, null là không mở.
  const [editing, setEditing] = useState<number | 'new' | null>(null)
  const closeForm = () => setEditing(null)

  return (
    <section className="rounded-lg bg-white p-4 shadow-sm md:p-6">
      <h2 className="mb-3 text-lg font-semibold">Phân loại, giá và tồn kho</h2>
      <ul className="mb-3 space-y-3">
        {product.variants.map((variant) =>
          editing === variant.id ? (
            <li key={variant.id}>
              <VariantForm productId={product.id} variant={variant} onClose={closeForm} />
            </li>
          ) : (
            <li key={variant.id} className="flex items-center gap-3 rounded-md border border-gray-200 p-3">
              <div className="mr-auto">
                <p className="font-semibold wrap-anywhere">
                  {variant.name}
                  {variant.isHidden && <span className="font-normal text-gray-600"> (đang ẩn)</span>}
                </p>
                <p className="text-sm">
                  {formatPrice(variant.price)}, còn {variant.stockQuantity.toLocaleString('vi-VN')} {product.unit}
                </p>
              </div>
              <button
                type="button"
                aria-label={`Sửa phân loại ${variant.name}`}
                onClick={() => setEditing(variant.id)}
                className={buttonClass}
              >
                Sửa
              </button>
            </li>
          ),
        )}
      </ul>
      {editing === 'new' ? (
        <VariantForm productId={product.id} onClose={closeForm} />
      ) : (
        <button type="button" onClick={() => setEditing('new')} className={buttonClass}>
          Thêm phân loại
        </button>
      )}
    </section>
  )
}
