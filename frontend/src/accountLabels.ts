import type { Account, AccountAction, AccountRole } from './types.ts'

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

// Những việc quản trị viên làm được với một tài khoản, dùng cho danh sách và trang cá nhân.
// Không đổi được quản trị viên nên không có việc nào; backend cũng từ chối.
export function getAccountActions(account: Account): AccountAction[] {
  if (account.role === 'Admin') return []
  return [account.status === 'Locked' ? 'unlock' : 'lock', account.role === 'Staff' ? 'demote' : 'promote']
}
