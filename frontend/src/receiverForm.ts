import type { SaveAddressRequest } from './types.ts'

// Các ô trong form nhận hàng. addressDetail (số nhà, tầng) chỉ có trên form, API không có ô này.
export type ReceiverForm = SaveAddressRequest & {
  addressDetail: string
}

// Ghép phần ghi thêm vào trước địa chỉ, ví dụ "Số 5" và "Phố Lê Lai, Hà Nội".
export function joinAddress(detail: string, address: string) {
  return [detail.trim(), address.trim()].filter((part) => part !== '').join(', ')
}

// Chuyển dữ liệu form thành dữ liệu gửi lên API.
export function toSaveRequest(form: ReceiverForm): SaveAddressRequest {
  return {
    receiverName: form.receiverName,
    receiverPhone: form.receiverPhone,
    receiverAddress: joinAddress(form.addressDetail, form.receiverAddress),
    latitude: form.latitude,
    longitude: form.longitude,
  }
}
