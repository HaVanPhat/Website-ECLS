import { Link } from 'react-router'
import { useIsStaff } from '../authStore.ts'
import { useCartLines, useCartStore } from '../cartStore.ts'
import ProductImage from '../components/ProductImage.tsx'
import QuantityInput from '../components/QuantityInput.tsx'
import { formatPrice } from '../format.ts'

export default function CartPage() {
  const isStaff = useIsStaff()
  const { lines, isPending, error, hasProblem, total } = useCartLines()
  const setQuantity = useCartStore((state) => state.setQuantity)
  const removeItem = useCartStore((state) => state.removeItem)

  if (isStaff) return <p>Tài khoản nhân viên không có giỏ hàng. Hãy đăng nhập bằng tài khoản khách hàng.</p>

  return (
    <>
      <title>Giỏ hàng | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Giỏ hàng</h1>

      {lines.length === 0 && (
        <p>
          Giỏ hàng đang trống.{' '}
          <Link to="/" className="text-brand-dark underline">
            Xem sản phẩm
          </Link>
        </p>
      )}
      {isPending && <p>Đang tải giỏ hàng...</p>}
      {error && (
        <p role="alert" className="text-red-700">
          {error.message}
        </p>
      )}

      {lines.length > 0 && !isPending && !error && (
        <>
          <ul className="space-y-3">
            {lines.map((line) => (
              <li key={line.variantId} className="flex gap-4 rounded-lg bg-white p-3 shadow-sm">
                <div className="w-24 shrink-0 text-center text-sm md:w-32">
                  <ProductImage imageUrl={line.product?.imageUrl ?? null} name={line.product?.name ?? ''} />
                </div>

                <div className="flex flex-1 flex-wrap items-center justify-between gap-3">
                  <div>
                    {line.product ? (
                      <Link to={`/products/${line.productId}`} className="font-semibold hover:underline">
                        {line.product.name}
                      </Link>
                    ) : (
                      <p className="font-semibold">Sản phẩm không còn trên trang</p>
                    )}
                    {line.variant && (
                      <p className="text-sm text-gray-600">
                        {line.variant.name}, {formatPrice(line.variant.price)} / {line.product?.unit}
                      </p>
                    )}
                    {line.problem && <p className="mt-1 font-medium text-red-700">{line.problem}</p>}
                  </div>

                  <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
                    {line.variant && line.variant.stockQuantity > 0 && (
                      <>
                        <QuantityInput
                          quantity={line.quantity}
                          max={line.variant.stockQuantity}
                          onChange={(quantity) => setQuantity(line.variantId, quantity)}
                        />
                        <p className="text-right md:min-w-24 font-medium">
                          {formatPrice(line.variant.price * line.quantity)}
                        </p>
                      </>
                    )}
                    <button
                      type="button"
                      onClick={() => removeItem(line.variantId)}
                      className="cursor-pointer text-red-700 underline"
                    >
                      Xóa
                    </button>
                  </div>
                </div>
              </li>
            ))}
          </ul>

          <div className="mt-6 flex flex-col items-end gap-3">
            {hasProblem ? (
              <p className="text-red-700">Hãy sửa hoặc xóa các món đang báo đỏ để đặt hàng.</p>
            ) : (
              <>
                <p className="text-lg">
                  Tổng tiền:{' '}
                  <span className="text-2xl font-semibold text-brand-dark">{formatPrice(total)}</span>
                </p>
                <Link
                  to="/checkout"
                  className="rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
                >
                  Đặt hàng
                </Link>
              </>
            )}
          </div>
        </>
      )}
    </>
  )
}
