import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { FormProvider, useForm } from 'react-hook-form'
import { Link, Navigate } from 'react-router'
import { createAddress, createOrder, getAddresses } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import { useCartLines, useCartStore } from '../cartStore.ts'
import FormField from '../components/FormField.tsx'
import ReceiverFields from '../components/ReceiverFields.tsx'
import { formatPrice } from '../format.ts'
import type { OrderDetail, SaveAddressRequest } from '../types.ts'

type CheckoutForm = SaveAddressRequest & {
  note: string
  saveAddress: boolean
}

export default function CheckoutPage() {
  const session = useAuthStore((state) => state.session)
  const clearCart = useCartStore((state) => state.clear)
  const { lines, isPending, error, hasProblem, total } = useCartLines()
  const queryClient = useQueryClient()
  // null nghĩa là chưa đặt xong.
  const [createdOrder, setCreatedOrder] = useState<OrderDetail | null>(null)
  // Đơn đã đặt được nhưng địa chỉ mới chưa lưu được vào sổ.
  const [addressNotSaved, setAddressNotSaved] = useState(false)
  // null nghĩa là khách chưa bấm chọn, khi đó dùng địa chỉ mặc định. 'new' là nhập địa chỉ khác.
  const [pickedId, setPickedId] = useState<number | 'new' | null>(null)
  const isCustomer = session?.user.roles.includes('Customer') ?? false
  const addressesQuery = useQuery({
    queryKey: ['addresses', session?.user.id],
    queryFn: getAddresses,
    enabled: isCustomer,
  })
  const addresses = addressesQuery.data ?? []
  // Không có địa chỉ nào được chọn thì hiện các ô để nhập.
  const selectedAddress = addresses.find((a) => (pickedId === null ? a.isDefault : a.id === pickedId))

  const form = useForm<CheckoutForm>({
    // Điền sẵn tên tài khoản, khách vẫn sửa được khi đặt cho người khác.
    defaultValues: {
      receiverName: session?.user.fullName,
      receiverAddress: '',
      addressDetail: '',
      latitude: null,
      longitude: null,
      saveAddress: true,
    },
  })
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = form

  async function onSubmit({ note, saveAddress, ...newAddress }: CheckoutForm) {
    const { receiverName, receiverPhone, receiverAddress, addressDetail, latitude, longitude } =
      selectedAddress ?? newAddress
    const receiver = { receiverName, receiverPhone, receiverAddress, addressDetail, latitude, longitude }

    try {
      const items = lines.map((line) => ({ productVariantId: line.variantId, quantity: line.quantity }))
      const order = await createOrder({ ...receiver, note, items })
      // Lưu địa chỉ sau khi có đơn, để đặt hỏng rồi bấm lại không lưu trùng.
      // Lưu hỏng thì chỉ nhắc nhẹ, vì đơn đã đặt xong.
      if (!selectedAddress && saveAddress) {
        await createAddress(receiver).catch(() => setAddressNotSaved(true))
        queryClient.invalidateQueries({ queryKey: ['addresses'] })
      }
      setCreatedOrder(order)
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
        {addressNotSaved && (
          <p className="mb-4">Địa chỉ chưa lưu được vào sổ. Bạn có thể thêm lại ở trang Địa chỉ.</p>
        )}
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
  if (!isCustomer) {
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

  if (isPending || addressesQuery.isPending) return <p>Đang tải giỏ hàng và địa chỉ...</p>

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
        <FormProvider {...form}>
          <form
            onSubmit={handleSubmit(onSubmit)}
            noValidate
            className="space-y-4 rounded-lg bg-white p-4 shadow-sm md:p-6"
          >
            {addresses.length > 0 && (
              <fieldset className="space-y-2">
                <legend className="mb-1 font-medium">Giao tới</legend>
                {addresses.map((address) => (
                  <label
                    key={address.id}
                    className="flex cursor-pointer gap-3 rounded-md border border-gray-300 p-3 has-checked:border-brand has-checked:bg-brand-light"
                  >
                    <input
                      type="radio"
                      name="address"
                      checked={selectedAddress?.id === address.id}
                      onChange={() => setPickedId(address.id)}
                    />
                    <span className="min-w-0 break-words">
                      <span className="font-medium">
                        {address.receiverName}, {address.receiverPhone}
                      </span>
                      {address.isDefault && <span className="text-sm text-brand-dark"> (mặc định)</span>}
                      <br />
                      {address.receiverAddress}
                      {address.addressDetail && (
                        <span className="block text-sm text-gray-600">Ghi chú: {address.addressDetail}</span>
                      )}
                    </span>
                  </label>
                ))}
                <label className="flex cursor-pointer gap-3 rounded-md border border-gray-300 p-3 has-checked:border-brand has-checked:bg-brand-light">
                  <input
                    type="radio"
                    name="address"
                    checked={!selectedAddress}
                    onChange={() => setPickedId('new')}
                  />
                  <span>Giao tới địa chỉ khác</span>
                </label>
              </fieldset>
            )}

            {addressesQuery.isError && (
              <p className="text-red-700">Không tải được sổ địa chỉ. Bạn vẫn nhập địa chỉ bên dưới để đặt hàng được.</p>
            )}

            {!selectedAddress && (
              <>
                <ReceiverFields />
                <label className="flex cursor-pointer items-center gap-2">
                  <input type="checkbox" {...field('saveAddress')} />
                  Lưu vào sổ địa chỉ
                </label>
              </>
            )}

            <FormField
              label="Ghi chú đơn hàng (không bắt buộc)"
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
        </FormProvider>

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
