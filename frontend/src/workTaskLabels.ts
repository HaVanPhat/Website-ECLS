import type { WorkTaskState } from './types.ts'

// Chữ và màu của từng trạng thái, dùng cho cả nhãn và ô lọc. Luôn có chữ đi kèm,
// để người khó phân biệt màu vẫn đọc được. Thứ tự ở đây là thứ tự trong ô lọc.
export const workTaskStates: Record<WorkTaskState, { label: string; className: string }> = {
  Unseen: { label: 'Chưa xem', className: 'bg-blue-100 text-brand-dark' },
  Todo: { label: 'Chưa hoàn thành', className: 'bg-gray-200 text-gray-800' },
  Overdue: { label: 'Quá hạn', className: 'bg-red-100 text-red-800' },
  InReview: { label: 'Đang kiểm tra', className: 'bg-yellow-100 text-yellow-800' },
  Done: { label: 'Đã hoàn thành', className: 'bg-green-100 text-green-800' },
}
