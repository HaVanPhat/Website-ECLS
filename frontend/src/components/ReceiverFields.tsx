import { useFormContext } from 'react-hook-form'
import type { SaveAddressRequest } from '../types.ts'
import FormField from './FormField.tsx'
import LocationPicker from './LocationPicker.tsx'

// Tên, số điện thoại, địa chỉ nhận hàng và ghi chú địa chỉ, dùng chung cho trang đặt hàng và sổ địa chỉ.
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
      <LocationPicker />
      <FormField
        label="Ghi chú địa chỉ (không bắt buộc)"
        placeholder="Số nhà, tầng, phòng..."
        error={errors.addressDetail?.message}
        {...field('addressDetail', { maxLength: { value: 200, message: 'Ghi chú địa chỉ tối đa 200 ký tự.' } })}
      />
    </>
  )
}
