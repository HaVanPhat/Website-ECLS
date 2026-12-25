import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Navigate } from 'react-router'
import { createOrder } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import { useCartLines, useCartStore } from '../cartStore.ts'
import FormField from '../components/FormField.tsx'
import { formatPrice } from '../format.ts'
import type { OrderDetail } from '../types.ts'

type CheckoutForm = {
  receiverName: string
  receiverPhone: string
  receiverAddress: string
  note: string
}

export default function CheckoutPage() {
  const session = useAuthStore((state) => state.session)
  const clearCart = useCartStore((state) => state.clear)
  const { lines, isPending, error, hasProblem, total } = useCartLines()
  const queryClient = useQueryClient()
  // null nghĩa là chưa đặt xong.
  const [createdOrder, setCreatedOrder] = useState<OrderDetail | null>(null)
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<CheckoutForm>({
    // Điền sẵn tên tài khoản, khách vẫn sửa được khi đặt cho người khác.
    defaultValues: { receiverName: session?.user.fullName },
  })

  async function onSubmit(form: CheckoutForm) {
    try {
      const items = lines.map((line) => ({ productVariantId: line.variantId, quantity: line.quantity }))
      setCreatedOrder(await createOrder({ ...form, items }))
      clearCart()
    } catch (error) {
      setError('root', { message: (error as Error).message })
      // Có thể vừa có người mua mất hàng, nên tải lại giá và tồn kho.
      queryClient.invalidateQueries({ queryKey: ['product'] })
    }
  }

  // Phải xét trước giỏ trống, vì đặt xong thì giỏ đã được xóa.
  if (createdOrder) {
    return (
      <div className="mx-auto max-w-md rounded-lg bg-white p-6 text-center shadow-sm">
        <title>Đặt hàng thành công | ECLS</title>
        <h1 className="mb-4 text-2xl font-bold">Đặt hàng thành công</h1>
        <p>
          Mã đơn của bạn là <strong>#{createdOrder.id}</strong>.
        </p>
        <p className="mb-4">Số tiền trả khi nhận hàng: {formatPrice(createdOrder.totalAmount)}</p>
        <Link
          to={`/orders/${createdOrder.id}`}
          className="mb-4 inline-block rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
        >
          Xem đơn hàng
        </Link>
        <p>
          <Link to="/" className="text-brand-dark underline">
            Tiếp tục xem sản phẩm
          </Link>
        </p>
      </div>
    )
  }

  // Giỏ nằm trong localStorage nên vẫn còn sau khi đăng nhập.
  if (!session) return <Navigate to="/login" state={{ from: '/checkout' }} replace />

  // Chỉ để báo sớm cho dễ hiểu. Backend vẫn tự chặn tài khoản không phải khách.
  if (!session.user.roles.includes('Customer')) {
    return <p>Tài khoản nhân viên không đặt hàng được. Hãy đăng nhập bằng tài khoản khách hàng.</p>
  }

  if (lines.length === 0) {
    return (
      <p>
        Giỏ hàng đang trống.{' '}
        <Link to="/" className="text-brand-dark underline">
          Xem sản phẩm
        </Link>
      </p>
    )
  }

  if (isPending) return <p>Đang tải giỏ hàng...</p>

  if (error) {
    return (
      <p role="alert" className="text-red-700">
        {error.message}
      </p>
    )
  }

  return (
    <>
      <title>Đặt hàng | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Đặt hàng</h1>

      <div className="grid items-start gap-6 md:grid-cols-2">
        <form
          onSubmit={handleSubmit(onSubmit)}
          noValidate
          className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
        >
          <FormField
            label="Tên người nhận"
            autoComplete="name"
            error={errors.receiverName?.message}
            {...field('receiverName', {
              validate: (value) => value.trim() !== '' || 'Vui lòng nhập tên người nhận.',
              maxLength: { value: 100, message: 'Tên người nhận tối đa 100 ký tự.' },
            })}
          />
          <FormField
            label="Số điện thoại"
            type="tel"
            autoComplete="tel"
            error={errors.receiverPhone?.message}
            {...field('receiverPhone', {
              required: 'Vui lòng nhập số điện thoại.',
              pattern: {
                value: /^0[0-9]{9,10}$/,
                message: 'Số điện thoại phải bắt đầu bằng 0 và có 10 hoặc 11 chữ số, viết liền.',
              },
            })}
          />
          <FormField
            label="Địa chỉ nhận hàng"
            autoComplete="street-address"
            error={errors.receiverAddress?.message}
            {...field('receiverAddress', {
              validate: (value) => value.trim() !== '' || 'Vui lòng nhập địa chỉ nhận hàng.',
              maxLength: { value: 500, message: 'Địa chỉ tối đa 500 ký tự.' },
            })}
          />
          <FormField
            label="Ghi chú (không bắt buộc)"
            error={errors.note?.message}
            {...field('note', { maxLength: { value: 500, message: 'Ghi chú tối đa 500 ký tự.' } })}
          />

          <p>Thanh toán bằng tiền mặt khi nhận hàng (COD).</p>

          {errors.root && (
            <p role="alert" className="text-red-700">
              {errors.root.message}
            </p>
          )}

          <button
            type="submit"
            // Khóa nút trong lúc gửi, để bấm hai lần không thành hai đơn.
            disabled={isSubmitting || hasProblem}
            className="w-full cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
          >
            {isSubmitting ? 'Đang đặt hàng...' : 'Đặt hàng'}
          </button>
        </form>

        <section className="rounded-lg bg-white p-4 shadow-sm md:p-6">
          <h2 className="mb-3 text-lg font-semibold">Đơn hàng của bạn</h2>
          <ul className="space-y-3">
            {lines.map((line) => (
              <li key={line.variantId} className="flex justify-between gap-4">
                <div>
                  <p>{line.product?.name ?? 'Sản phẩm không còn trên trang'}</p>
                  <p className="text-sm text-gray-600">
                    {line.variant && `${line.variant.name}, `}số lượng {line.quantity}
                  </p>
                  {line.problem && <p className="font-medium text-red-700">{line.problem}</p>}
                </div>
                {line.variant && (
                  <p className="whitespace-nowrap">{formatPrice(line.variant.price * line.quantity)}</p>
                )}
              </li>
            ))}
          </ul>
          {!hasProblem && (
            <p className="mt-4 flex justify-between border-t border-gray-200 pt-4 text-lg font-semibold">
              <span>Tổng tiền</span>
              <span className="text-brand-dark">{formatPrice(total)}</span>
            </p>
          )}
          <Link to="/cart" className="mt-3 inline-block text-brand-dark underline">
            Sửa giỏ hàng
          </Link>
        </section>
      </div>
    </>
  )
}
