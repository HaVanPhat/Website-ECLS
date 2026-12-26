export const documentTypes = '.pdf,.docx,.xlsx'
export const maxDocumentMegabytes = 10

// Báo ngay, không phải chờ gửi hết file lớn rồi mới biết. Backend vẫn kiểm tra lại, kể cả nội dung file.
export function validateDocument(files: FileList | null) {
  const file = files?.[0]
  if (!file) return true
  if (!/\.(pdf|docx|xlsx)$/i.test(file.name)) return 'Chỉ nhận file PDF, Word (.docx) hoặc Excel (.xlsx).'
  return file.size <= maxDocumentMegabytes * 1024 * 1024 || `File tối đa ${maxDocumentMegabytes} MB.`
}
