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

// Quản trị viên thấy mọi việc và giao việc. Nhân viên chỉ thấy việc của mình.
export default function AdminTaskPage() {
  const isAdmin = useIsAdmin()
  const userId = useAuthStore((state) => state.session?.user.id)
  const [searchParams] = useSearchParams()
  const assigneeId = searchParams.get('assigneeId') ?? ''
  const state = searchParams.get('state') ?? ''
  const page = Math.max(1, Math.floor(Number(searchParams.get('page'))) || 1)

  // Mỗi lúc chỉ mở một form: 'new' là giao việc mới, số là mã việc đang sửa, null là không mở.
  const [editing, setEditing] = useState<number | 'new' | null>(null)
  const closeForm = () => setEditing(null)

  // Có userId để đổi tài khoản trên cùng máy thì không thấy việc của người trước.
  const tasksQuery = useQuery({
    queryKey: ['work-tasks', userId, assigneeId, state, page],
    queryFn: () => getWorkTasks(assigneeId, state, page),
  })
  // Nhân viên không lọc theo người làm nên không cần danh sách này.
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
      <AdminFilter selects={isAdmin ? [assigneeFilter, stateFilter] : [stateFilter]} />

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
