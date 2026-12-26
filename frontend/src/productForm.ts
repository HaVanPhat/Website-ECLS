import type { SaveProductRequest } from './types.ts'

// Giá trị của các ô chung. Ô chọn luôn cho ra chữ, nên categoryId ở đây là chữ, khi gửi mới đổi sang số.
export type ProductInfoForm = {
  categoryId: string
  name: string
  description: string
  producerName: string
  unit: string
}

export function toProductRequest(form: ProductInfoForm): SaveProductRequest {
  return {
    categoryId: Number(form.categoryId),
    name: form.name,
    description: form.description,
    producerName: form.producerName,
    unit: form.unit,
  }
}
