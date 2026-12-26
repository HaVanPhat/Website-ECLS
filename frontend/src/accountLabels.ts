import type { AccountAction, AccountRole } from './types.ts'

// Chữ tiếng Việt của vai trò và các nút, dùng chung cho bảng, bộ lọc và phần xác nhận.
export const roleLabels: Record<AccountRole, string> = {
  Customer: 'Khách hàng',
  Staff: 'Nhân viên',
  Admin: 'Quản trị viên',
}

export const actionLabels: Record<AccountAction, string> = {
  lock: 'Khóa',
  unlock: 'Mở khóa',
  promote: 'Đưa lên nhân viên',
  demote: 'Gỡ quyền nhân viên',
}
