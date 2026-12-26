import type { SubmitEvent } from 'react'
import { useSearchParams } from 'react-router'

type AdminFilterProps = {
  // Tên của ô chọn trên địa chỉ, ví dụ "status" hoặc "categoryId".
  selectName: string
  selectLabel: string
  allLabel: string
  options: { value: string; label: string }[]
  searchLabel: string
}

// Ô chọn và ô tìm kiếm ở đầu bảng. Điều kiện lọc nằm trên địa chỉ, nên tải lại trang vẫn còn.
export default function AdminFilter({ selectName, selectLabel, allLabel, options, searchLabel }: AdminFilterProps) {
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
      <select
        aria-label={selectLabel}
        value={searchParams.get(selectName) ?? ''}
        onChange={(event) => applyFilter(selectName, event.target.value)}
        className="rounded-md border border-gray-300 bg-white px-3 py-2"
      >
        <option value="">{allLabel}</option>
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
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
    </div>
  )
}
