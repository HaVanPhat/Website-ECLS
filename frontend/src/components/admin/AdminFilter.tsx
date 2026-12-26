import type { SubmitEvent } from 'react'
import { useSearchParams } from 'react-router'

type FilterSelect = {
  // Tên của ô chọn trên địa chỉ, ví dụ "status" hoặc "categoryId".
  name: string
  label: string
  // Chữ của lựa chọn không lọc, ví dụ "Mọi trạng thái".
  allLabel: string
  options: { value: string; label: string }[]
}

type AdminFilterProps = {
  selects: FilterSelect[]
  // Không có thì trang không hiện ô tìm kiếm.
  searchLabel?: string
}

// Các ô chọn và ô tìm kiếm ở đầu danh sách. Điều kiện lọc nằm trên địa chỉ, nên tải lại trang vẫn còn.
export default function AdminFilter({ selects, searchLabel }: AdminFilterProps) {
  const [searchParams, setSearchParams] = useSearchParams()
  const currentSearch = searchParams.get('search') ?? ''

  function applyFilter(name: string, value: string) {
    const params = new URLSearchParams(searchParams)
    if (value) params.set(name, value)
    else params.delete(name)
    // Đổi điều kiện thì xem lại từ trang 1.
    params.delete('page')
    setSearchParams(params)
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    applyFilter('search', String(new FormData(event.currentTarget).get('search')).trim())
  }

  return (
    <div className="mb-4 flex flex-wrap gap-3">
      {selects.map((select) => (
        <select
          key={select.name}
          aria-label={select.label}
          value={searchParams.get(select.name) ?? ''}
          onChange={(event) => applyFilter(select.name, event.target.value)}
          className="rounded-md border border-gray-300 bg-white px-3 py-2"
        >
          <option value="">{select.allLabel}</option>
          {select.options.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      ))}
      {searchLabel && (
        <form onSubmit={handleSubmit} role="search" className="flex min-w-64 flex-1">
          <input
            key={currentSearch}
            name="search"
            type="search"
            defaultValue={currentSearch}
            maxLength={100}
            placeholder={searchLabel}
            aria-label={searchLabel}
            className="min-w-0 flex-1 rounded-l-md border border-gray-300 bg-white px-3 py-2"
          />
          <button type="submit" className="cursor-pointer rounded-r-md bg-brand px-4 py-2 text-white hover:bg-brand-dark">
            Tìm
          </button>
        </form>
      )}
    </div>
  )
}
