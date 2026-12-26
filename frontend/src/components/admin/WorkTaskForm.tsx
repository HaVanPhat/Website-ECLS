import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { createWorkTask, getAssignees, updateWorkTask } from '../../api.ts'
import type { WorkTask } from '../../types.ts'
import { validateDocument } from '../../workTaskFiles.ts'
import FormField from '../FormField.tsx'
import DocumentField from './DocumentField.tsx'

type WorkTaskFormProps = {
  // Không có task nghĩa là đang giao việc mới.
  task?: WorkTask
  onClose: () => void
}

type WorkTaskFields = {
  title: string
  description: string
  // Ô chọn của trình duyệt luôn trả về chữ.
  assigneeId: string
  dueDate: string
  // Ô chọn file luôn trả về danh sách, dù chỉ chọn một file.
  attachment: FileList | null
  removeAttachment: boolean
}

export default function WorkTaskForm({ task, onClose }: WorkTaskFormProps) {
  const queryClient = useQueryClient()
  const assigneesQuery = useQuery({ queryKey: ['assignees'], queryFn: getAssignees })
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<WorkTaskFields>({
    defaultValues: {
      title: task?.title ?? '',
      description: task?.description ?? '',
      assigneeId: task ? String(task.assigneeId) : '',
      dueDate: task?.dueDate ?? '',
      removeAttachment: false,
    },
  })

  async function onSubmit(form: WorkTaskFields) {
    const request = { ...form, attachment: form.attachment?.[0] }
    try {
      if (task) await updateWorkTask(task.id, request)
      else await createWorkTask(request)
    } catch (error) {
      setError('root', { message: (error as Error).message })
      // Người khác có thể vừa đổi trạng thái. Tải lại để đóng form thì thấy ngay trạng thái mới.
      await queryClient.invalidateQueries({ queryKey: ['work-tasks'] })
      return
    }
    await queryClient.invalidateQueries({ queryKey: ['work-tasks'] })
    onClose()
  }

  // Chờ có danh sách người làm rồi mới vẽ form, nếu không ô chọn không hiện đúng người đang được giao.
  if (assigneesQuery.isPending) return <p>Đang tải danh sách nhân viên...</p>
  if (assigneesQuery.isError) {
    return (
      <p role="alert" className="text-red-700">
        {assigneesQuery.error.message}
      </p>
    )
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-3 rounded-lg bg-white p-4 shadow-sm">
      <FormField
        label="Tên việc"
        error={errors.title?.message}
        {...field('title', {
          validate: (value) => value.trim() !== '' || 'Vui lòng nhập tên việc.',
          maxLength: { value: 200, message: 'Tên việc tối đa 200 ký tự.' },
        })}
      />
      <DocumentField
        label={task?.attachmentName ? 'Thay file giao việc (không bắt buộc)' : 'Nội dung (không bắt buộc)'}
        error={errors.attachment?.message}
        {...field('attachment', { validate: validateDocument })}
      />
      {task?.attachmentName && (
        <div className="wrap-anywhere">
          <p>Đang ghim: {task.attachmentName}</p>
          <label className="mt-1 inline-flex items-center gap-2">
            <input type="checkbox" {...field('removeAttachment')} />
            Gỡ file này
          </label>
        </div>
      )}
      <FormField
        label="Ghi chú (không bắt buộc)"
        error={errors.description?.message}
        {...field('description', {
          maxLength: { value: 500, message: 'Ghi chú tối đa 500 ký tự.' },
        })}
      />
      <div className="grid gap-3 md:grid-cols-2">
        <div>
          <label htmlFor="assigneeId" className="mb-1 block font-medium">
            Người làm
          </label>
          <select
            id="assigneeId"
            aria-invalid={errors.assigneeId ? true : undefined}
            aria-describedby={errors.assigneeId ? 'assigneeId-error' : undefined}
            className={`w-full rounded-md border bg-white px-3 py-2 ${errors.assigneeId ? 'border-red-700' : 'border-gray-300'}`}
            {...field('assigneeId', { required: 'Vui lòng chọn người làm.' })}
          >
            <option value="">Chọn người làm</option>
            {assigneesQuery.data.map((assignee) => (
              <option key={assignee.id} value={assignee.id}>
                {assignee.fullName} ({assignee.email})
              </option>
            ))}
          </select>
          {errors.assigneeId && (
            <p id="assigneeId-error" className="mt-1 text-sm text-red-700">
              {errors.assigneeId.message}
            </p>
          )}
        </div>
        <FormField
          label="Hạn"
          type="date"
          error={errors.dueDate?.message}
          {...field('dueDate', { required: 'Vui lòng chọn hạn.' })}
        />
      </div>
      {errors.root && (
        <p role="alert" className="text-red-700">
          {errors.root.message}
        </p>
      )}
      <div className="flex gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang lưu...' : task ? 'Lưu' : 'Giao việc'}
        </button>
        <button
          type="button"
          disabled={isSubmitting}
          onClick={onClose}
          className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60"
        >
          Thôi
        </button>
      </div>
    </form>
  )
}
