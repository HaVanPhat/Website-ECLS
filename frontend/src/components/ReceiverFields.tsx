import { useFormContext } from 'react-hook-form'
import type { SaveAddressRequest } from '../types.ts'
import FormField from './FormField.tsx'

// Ba ô thông tin nhận hàng, dùng chung cho trang đặt hàng và sổ địa chỉ.
// useFormContext lấy form từ thẻ FormProvider bọc bên ngoài, nên không phải truyền qua props.
export default function ReceiverFields() {
  const {
    register: field,
    formState: { errors },
  } = useFormContext<SaveAddressRequest>()

  return (
    <>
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
    </>
  )
}
