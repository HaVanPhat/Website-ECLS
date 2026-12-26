import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { approveWorkTask, setWorkTaskSeen } from '../../api.ts'
import { useAuthStore, useIsAdmin } from '../../authStore.ts'
import { formatDate } from '../../format.ts'
import type { WorkTask } from '../../types.ts'
import { workTaskStates } from '../../workTaskLabels.ts'
import ReturnTaskForm from './ReturnTaskForm.tsx'
import SubmitTaskForm from './SubmitTaskForm.tsx'
import TaskFile from './TaskFile.tsx'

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
  // Form đang mở: nộp báo cáo hoặc trả lại, null là không mở.
  const [openForm, setOpenForm] = useState<'submit' | 'return' | null>(null)

  // Lỗi cũng tải lại danh sách, vì người khác có thể vừa đổi trạng thái.
  const reload = () => queryClient.invalidateQueries({ queryKey: ['work-tasks'] })
  const approve = useMutation({ mutationFn: () => approveWorkTask(task.id), onSettled: reload })

  const changeSeen = useMutation({ mutationFn: (isSeen: boolean) => setWorkTaskSeen(task.id, isSeen), onSettled: reload })
  const error = approve.error ?? changeSeen.error

  function closeForm() {
    setOpenForm(null)
    // Bị lỗi thường là do người khác vừa đổi trạng thái, nên lần nào đóng form cũng tải lại.
    void reload()
  }

  const isOpen = task.state !== 'InReview' && task.state !== 'Done'
  // Việc của chính mình và chưa gửi kiểm tra.
  const canSubmit = isOpen && task.assigneeId === userId
  const canEdit = isOpen && isAdmin
  const canReview = task.state === 'InReview' && isAdmin
  // Việc quá hạn mà chưa xem thì có hai nhãn.
  const states = task.isUnseen && task.state !== 'Unseen' ? [task.state, 'Unseen' as const] : [task.state]

  return (
    <li className="rounded-lg bg-white p-4 wrap-anywhere shadow-sm">
      <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
        <h2 className="text-lg font-semibold">{task.title}</h2>
        {states.map((state) => (
          <span
            key={state}
            className={`rounded-full px-3 py-1 text-sm font-medium whitespace-nowrap ${workTaskStates[state].className}`}
          >
            {workTaskStates[state].label}
          </span>
        ))}
      </div>
      <p className="mt-1 text-sm text-gray-600">
        Hạn {formatDate(task.dueDate)}, người làm: {task.assigneeName}, người giao: {task.createdByName}
      </p>
      {/* whitespace-pre-line giữ nguyên các chỗ xuống dòng của những việc tạo trước khi có file. */}
      {task.attachmentName && (
        <TaskFile taskId={task.id} kind="attachment" label="File giao việc" name={task.attachmentName} />
      )}
      {task.description && <p className="mt-3 whitespace-pre-line">{task.description}</p>}
      {task.reportName && <TaskFile taskId={task.id} kind="report" label="File báo cáo" name={task.reportName} />}
      {task.returnReason && task.state !== 'Done' && (
        <p className="mt-3 rounded-md bg-red-50 px-3 py-2 text-red-800">Lý do trả lại: {task.returnReason}</p>
      )}

      {error && (
        <p role="alert" className="mt-3 text-red-700">
          {error.message}
        </p>
      )}

      {canReview && openForm === 'return' ? (
        <ReturnTaskForm taskId={task.id} onClose={closeForm} />
      ) : canSubmit && openForm === 'submit' ? (
        <SubmitTaskForm task={task} onClose={closeForm} />
      ) : (
        (canSubmit || canEdit || canReview) && (
          <div className="mt-3 flex flex-wrap gap-3">
            {canSubmit && (
              <>
                <button type="button" onClick={() => setOpenForm('submit')} className={primaryButton}>
                  Gửi kiểm tra
                </button>
                <button
                  type="button"
                  disabled={changeSeen.isPending}
                  onClick={() => changeSeen.mutate(task.isUnseen)}
                  className={secondaryButton}
                >
                  {task.isUnseen ? 'Đánh dấu đã xem' : 'Đánh dấu chưa xem'}
                </button>
              </>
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
                  onClick={() => setOpenForm('return')}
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
