import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { approveWorkTask, submitWorkTask } from '../../api.ts'
import { useAuthStore, useIsAdmin } from '../../authStore.ts'
import { formatDate } from '../../format.ts'
import type { WorkTask } from '../../types.ts'
import { workTaskStates } from '../../workTaskLabels.ts'
import ReturnTaskForm from './ReturnTaskForm.tsx'

type WorkTaskItemProps = {
  task: WorkTask
  onEdit: () => void
}

const primaryButton =
  'cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60'
const secondaryButton =
  'cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

// Một công việc trong danh sách. Nút nào hiện ra tùy theo trạng thái và người đang xem,
// còn chặn thật là ở backend.
export default function WorkTaskItem({ task, onEdit }: WorkTaskItemProps) {
  const queryClient = useQueryClient()
  const isAdmin = useIsAdmin()
  const userId = useAuthStore((state) => state.session?.user.id)
  const [isReturning, setIsReturning] = useState(false)

  // Lỗi cũng tải lại danh sách, vì người khác có thể vừa đổi trạng thái.
  const reload = () => queryClient.invalidateQueries({ queryKey: ['work-tasks'] })
  const submit = useMutation({ mutationFn: () => submitWorkTask(task.id), onSettled: reload })
  const approve = useMutation({ mutationFn: () => approveWorkTask(task.id), onSettled: reload })

  function closeReturnForm() {
    setIsReturning(false)
    // Trả lại bị lỗi thường là do người khác đã duyệt trước, nên tải lại để thấy trạng thái mới.
    void reload()
  }

  const isOpen = task.state === 'Todo' || task.state === 'Overdue'
  const canSubmit = isOpen && task.assigneeId === userId
  const canEdit = isOpen && isAdmin
  const canReview = task.state === 'InReview' && isAdmin
  const { label, className } = workTaskStates[task.state]
  const error = submit.error ?? approve.error

  return (
    <li className="rounded-lg bg-white p-4 wrap-anywhere shadow-sm">
      <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
        <h2 className="text-lg font-semibold">{task.title}</h2>
        <span className={`rounded-full px-3 py-1 text-sm font-medium whitespace-nowrap ${className}`}>{label}</span>
      </div>
      <p className="mt-1 text-sm text-gray-600">
        Hạn {formatDate(task.dueDate)}, người làm: {task.assigneeName}, người giao: {task.createdByName}
      </p>
      {/* whitespace-pre-line giữ nguyên các chỗ xuống dòng mà quản trị viên đã gõ. */}
      {task.description && <p className="mt-3 whitespace-pre-line">{task.description}</p>}
      {task.returnReason && task.state !== 'Done' && (
        <p className="mt-3 rounded-md bg-red-50 px-3 py-2 text-red-800">Lý do trả lại: {task.returnReason}</p>
      )}

      {error && (
        <p role="alert" className="mt-3 text-red-700">
          {error.message}
        </p>
      )}

      {canReview && isReturning ? (
        <div className="mt-3">
          <ReturnTaskForm taskId={task.id} onClose={closeReturnForm} />
        </div>
      ) : (
        (canSubmit || canEdit || canReview) && (
          <div className="mt-3 flex flex-wrap gap-3">
            {canSubmit && (
              <button type="button" disabled={submit.isPending} onClick={() => submit.mutate()} className={primaryButton}>
                {submit.isPending ? 'Đang gửi...' : 'Gửi kiểm tra'}
              </button>
            )}
            {canReview && (
              <>
                <button
                  type="button"
                  disabled={approve.isPending}
                  onClick={() => approve.mutate()}
                  className={primaryButton}
                >
                  {approve.isPending ? 'Đang lưu...' : 'Duyệt'}
                </button>
                <button
                  type="button"
                  disabled={approve.isPending}
                  onClick={() => setIsReturning(true)}
                  className={secondaryButton}
                >
                  Trả lại
                </button>
              </>
            )}
            {canEdit && (
              <button type="button" onClick={onEdit} className={secondaryButton}>
                Sửa
              </button>
            )}
          </div>
        )
      )}
    </li>
  )
}
