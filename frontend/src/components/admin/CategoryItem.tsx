import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { deleteCategory } from '../../api.ts'
import type { Category } from '../../types.ts'

type CategoryItemProps = {
  category: Category
  onEdit: () => void
}

const buttonClass =
  'cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

export default function CategoryItem({ category, onEdit }: CategoryItemProps) {
  const queryClient = useQueryClient()
  // Bấm "Xóa" thì hỏi lại một lần, tránh bấm nhầm.
  const [isConfirming, setIsConfirming] = useState(false)
  const remove = useMutation({
    mutationFn: () => deleteCategory(category.id),
    onSettled: () => {
      setIsConfirming(false)
      return queryClient.invalidateQueries({ queryKey: ['categories'] })
    },
  })

  return (
    <li className="flex flex-wrap items-center gap-2 rounded-lg bg-white p-4 shadow-sm">
      <p className="mr-auto font-semibold wrap-anywhere">{category.name}</p>
      {isConfirming ? (
        <>
          <span>Xóa danh mục này?</span>
          <button
            type="button"
            disabled={remove.isPending}
            onClick={() => remove.mutate()}
            className="cursor-pointer rounded-md bg-red-700 px-3 py-2 text-white hover:bg-red-800 disabled:cursor-default disabled:opacity-60"
          >
            Xác nhận xóa
          </button>
          <button
            type="button"
            disabled={remove.isPending}
            onClick={() => setIsConfirming(false)}
            className={buttonClass}
          >
            Không xóa
          </button>
        </>
      ) : (
        <>
          <button type="button" onClick={onEdit} className={buttonClass}>
            Sửa
          </button>
          <button type="button" onClick={() => setIsConfirming(true)} className={buttonClass}>
            Xóa
          </button>
        </>
      )}
      {remove.isError && (
        <p role="alert" className="w-full text-red-700">
          {remove.error.message}
        </p>
      )}
    </li>
  )
}
