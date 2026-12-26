import { useQuery } from '@tanstack/react-query'
import { getUnseenTaskCount } from './api.ts'
import { useAuthStore, useIsStaff } from './authStore.ts'

// Số việc chưa xem của nhân viên đang đăng nhập, khách thì luôn là 0.
// Khóa bắt đầu bằng 'work-tasks' nên thao tác nào tải lại danh sách việc thì số này cũng tải lại theo.
export function useUnseenTaskCount() {
  const isStaff = useIsStaff()
  const userId = useAuthStore((state) => state.session?.user.id)
  const { data = 0 } = useQuery({
    queryKey: ['work-tasks', 'unseen-count', userId],
    queryFn: getUnseenTaskCount,
    enabled: isStaff,
    // Việc do người khác giao nên phải tự hỏi lại, mỗi 30 giây. Trang đang bị ẩn thì tạm dừng.
    refetchInterval: 30_000,
  })

  return isStaff ? data : 0
}
