import type { SubmitEvent } from 'react'
import { useSearchParams } from 'react-router'
import { getDatePresets } from '../../dateRange.ts'

type DateRangeFilterProps = {
  from: string
  to: string
}

const inputClass = 'rounded-md border border-gray-300 bg-white px-3 py-2'

// Nút chọn nhanh và hai ô ngày. Khoảng ngày nằm trên địa chỉ, nên tải lại trang vẫn còn.
export default function DateRangeFilter({ from, to }: DateRangeFilterProps) {
  const [searchParams, setSearchParams] = useSearchParams()

  // Chỉ đổi ngày, giữ nguyên các điều kiện lọc khác đang có trên địa chỉ.
  function applyRange(newFrom: string, newTo: string) {
    const params = new URLSearchParams(searchParams)
    params.set('from', newFrom)
    params.set('to', newTo)
    // Đổi ngày thì xem lại từ trang 1.
    params.delete('page')
    setSearchParams(params)
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    applyRange(String(form.get('from')), String(form.get('to')))
  }

  return (
    <div className="mb-4 flex flex-wrap items-end gap-3">
      {getDatePresets().map((preset) => {
        const isSelected = preset.from === from && preset.to === to
        return (
          <button
            key={preset.label}
            type="button"
            aria-pressed={isSelected}
            onClick={() => applyRange(preset.from, preset.to)}
            className={`cursor-pointer rounded-md border px-4 py-2 ${isSelected ? 'border-brand bg-brand text-white' : 'border-gray-300 bg-white hover:border-brand'}`}
          >
            {preset.label}
          </button>
        )
      })}
      {/* Đổi key thì React tạo lại form, nhờ vậy bấm nút chọn nhanh là hai ô ngày cũng đổi theo. */}
      <form key={`${from}_${to}`} onSubmit={handleSubmit} className="flex flex-wrap items-end gap-3">
        <label>
          <span className="mb-1 block text-sm">Từ ngày</span>
          <input type="date" name="from" defaultValue={from} required className={inputClass} />
        </label>
        <label>
          <span className="mb-1 block text-sm">Đến ngày</span>
          <input type="date" name="to" defaultValue={to} required className={inputClass} />
        </label>
        <button type="submit" className="cursor-pointer rounded-md border border-brand bg-brand px-4 py-2 text-white hover:bg-brand-dark">
          Xem
        </button>
      </form>
    </div>
  )
}
