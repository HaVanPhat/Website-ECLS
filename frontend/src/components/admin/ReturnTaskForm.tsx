import { useForm } from 'react-hook-form'
import { returnWorkTask } from '../../api.ts'
import FormField from '../FormField.tsx'

type ReturnTaskFormProps = {
  taskId: number
  onClose: () => void
}

// Form nhập lý do khi quản trị viên trả lại việc. Người làm sẽ đọc được lý do này.
export default function ReturnTaskForm({ taskId, onClose }: ReturnTaskFormProps) {
  const {
    register: field,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<{ reason: string }>()

  async function onSubmit({ reason }: { reason: string }) {
    try {
      await returnWorkTask(taskId, reason)
    } catch (error) {
      setError('root', { message: (error as Error).message })
      return
    }
    onClose()
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="mt-3 max-w-xl space-y-3">
      <FormField
        label="Cần sửa gì?"
        error={errors.reason?.message}
        {...field('reason', {
          validate: (value) => value.trim() !== '' || 'Vui lòng nhập lý do trả lại.',
          maxLength: { value: 500, message: 'Lý do trả lại tối đa 500 ký tự.' },
        })}
      />
      {errors.root && (
        <p role="alert" className="text-red-700">
          {errors.root.message}
        </p>
      )}
      <div className="flex gap-3">
        <button
          type="submit"
          disabled={isSubmitting}
          className="cursor-pointer rounded-md bg-red-700 px-4 py-2 font-medium text-white hover:bg-red-800 disabled:cursor-default disabled:opacity-60"
        >
          {isSubmitting ? 'Đang lưu...' : 'Xác nhận trả lại'}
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
