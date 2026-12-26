import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { getAssignees, getWorkTasks } from '../../api.ts'
import { useAuthStore, useIsAdmin } from '../../authStore.ts'
import AdminFilter from '../../components/admin/AdminFilter.tsx'
import AdminPageHeader from '../../components/admin/AdminPageHeader.tsx'
import WorkTaskForm from '../../components/admin/WorkTaskForm.tsx'
import WorkTaskItem from '../../components/admin/WorkTaskItem.tsx'
import Pagination from '../../components/Pagination.tsx'
import { workTaskStates } from '../../workTaskLabels.ts'

const stateFilter = {
  name: 'state',
  label: 'Lọc theo trạng thái',
  allLabel: 'Mọi trạng thái',
  options: Object.entries(workTaskStates).map(([value, { label }]) => ({ value, label })),
}

// Nhân viên không có danh sách nhân viên để lọc, nên chỉ chọn giữa việc của mình và của mọi người.
const scopeFilter = {
  name: 'scope',
  label: 'Lọc theo người làm',
  allLabel: 'Việc của tôi',
  options: [{ value: 'all', label: 'Việc của mọi người' }],
}

// Ai cũng xem được mọi việc và file kèm theo, nhưng chỉ quản trị viên giao việc và duyệt.
export default function AdminTaskPage() {
  const isAdmin = useIsAdmin()
  const userId = useAuthStore((state) => state.session?.user.id)
  const [searchParams] = useSearchParams()
  const showsOwnTasks = !isAdmin && searchParams.get('scope') !== 'all'
  const assigneeId = showsOwnTasks ? String(userId) : (searchParams.get('assigneeId') ?? '')
  const state = searchParams.get('state') ?? ''
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  // Mỗi lúc chỉ mở một form: 'new' là giao việc mới, số là mã việc đang sửa, null là không mở.
  const [editing, setEditing] = useState<number | 'new' | null>(null)
  const closeForm = () => setEditing(null)

  // Có userId để đổi tài khoản trên cùng máy thì không thấy lý do trả lại của người trước.
  const tasksQuery = useQuery({
    queryKey: ['work-tasks', userId, assigneeId, state, page],
    queryFn: () => getWorkTasks(assigneeId, state, page),
    // Cùng nhịp với số việc chưa xem trên menu, để số vừa tăng thì việc mới cũng hiện. Đang lỗi thì thử lại sớm hơn.
    refetchInterval: (query) => (query.state.error ? 3000 : 30_000),
  })
  // Backend chỉ cho quản trị viên lấy danh sách này.
  const assigneesQuery = useQuery({ queryKey: ['assignees'], queryFn: getAssignees, enabled: isAdmin })
  const assigneeFilter = {
    name: 'assigneeId',
    label: 'Lọc theo người làm',
    allLabel: 'Mọi người làm',
    options: (assigneesQuery.data ?? []).map(({ id, fullName }) => ({ value: String(id), label: fullName })),
  }

  return (
    <>
      <title>Công việc | ECLS</title>
      <AdminPageHeader title="Công việc">
        {isAdmin &&
          (editing === 'new' ? (
            <WorkTaskForm onClose={closeForm} />
          ) : (
            <button
              type="button"
              onClick={() => setEditing('new')}
              className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
            >
              Giao việc
            </button>
          ))}
      </AdminPageHeader>
      <AdminFilter selects={isAdmin ? [assigneeFilter, stateFilter] : [scopeFilter, stateFilter]} />

      {tasksQuery.isPending && <p>Đang tải công việc...</p>}
      {tasksQuery.isError && (
        <p role="alert" className="text-red-700">
          {tasksQuery.error.message}
        </p>
      )}
      {tasksQuery.data?.items.length === 0 && <p>Không có công việc nào.</p>}

      {tasksQuery.data && tasksQuery.data.items.length > 0 && (
        <>
          <ul className="space-y-3">
            {tasksQuery.data.items.map((task) =>
              editing === task.id ? (
                <li key={task.id}>
                  <WorkTaskForm task={task} onClose={closeForm} />
                </li>
              ) : (
                <WorkTaskItem key={task.id} task={task} onEdit={() => setEditing(task.id)} />
              ),
            )}
          </ul>
          <Pagination page={tasksQuery.data.page} totalPages={tasksQuery.data.totalPages} />
        </>
      )}
    </>
  )
}
