import { useMutation } from '@tanstack/react-query'
import { getWorkTaskFile } from '../../api.ts'
import type { WorkTaskFileKind } from '../../types.ts'

type TaskFileProps = {
  taskId: number
  kind: WorkTaskFileKind
  label: string
  name: string
}

const buttonClass = 'cursor-pointer text-brand-dark underline disabled:cursor-default disabled:opacity-60'

// Tên file kèm nút xem và tải về. Trình duyệt chỉ tự xem được PDF, Word và Excel thì phải tải về rồi mở.
export default function TaskFile({ taskId, kind, label, name }: TaskFileProps) {
  const isPdf = name.toLowerCase().endsWith('.pdf')

  const open = useMutation({
    mutationFn: async (action: 'view' | 'download') => {
      const content = await getWorkTaskFile(taskId, kind)
      // Ghi rõ là PDF thì trình duyệt mới mở để xem. Địa chỉ blob: là địa chỉ tạm, chỉ có trên máy này.
      const url = URL.createObjectURL(isPdf ? new Blob([content], { type: 'application/pdf' }) : content)
      const link = document.createElement('a')
      link.href = url
      if (action === 'view') link.target = '_blank'
      else link.download = name
      link.click()
      // Chờ một lúc rồi mới bỏ địa chỉ tạm, để trình duyệt kịp mở hoặc lưu file.
      setTimeout(() => URL.revokeObjectURL(url), 60_000)
    },
  })

  return (
    <div className="mt-3">
      <p className="flex flex-wrap gap-x-3">
        <span>
          {label}: {name}
        </span>
        {isPdf && (
          <button
            type="button"
            aria-label={`Xem ${name}`}
            disabled={open.isPending}
            onClick={() => open.mutate('view')}
            className={buttonClass}
          >
            Xem
          </button>
        )}
        <button
          type="button"
          aria-label={`Tải về ${name}`}
          disabled={open.isPending}
          onClick={() => open.mutate('download')}
          className={buttonClass}
        >
          Tải về
        </button>
      </p>
      {open.isError && (
        <p role="alert" className="text-red-700">
          {open.error.message}
        </p>
      )}
    </div>
  )
}
