// Quy tắc cho các ô của phân loại, dùng chung cho form thêm sản phẩm và form sửa phân loại.
// Backend cũng kiểm tra y như vậy, ở đây chỉ để báo lỗi sớm cho nhân viên.

function wholeNumber(max: number, message: string) {
  return (value: string) => (/^\d+$/.test(value.trim()) && Number(value) <= max) || message
}

export const variantRules = {
  name: {
    validate: (value: string) => value.trim() !== '' || 'Vui lòng nhập tên phân loại.',
    maxLength: { value: 100, message: 'Tên phân loại tối đa 100 ký tự.' },
  },
  price: { validate: wholeNumber(1_000_000_000, 'Giá chỉ gồm chữ số, ví dụ 50000, tối đa 1 tỷ.') },
  stockQuantity: { validate: wholeNumber(1_000_000, 'Tồn kho chỉ gồm chữ số, tối đa 1000000.') },
}
