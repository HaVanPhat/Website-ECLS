import { Link, useSearchParams } from 'react-router'

type PaginationProps = {
  page: number
  totalPages: number
}

export default function Pagination({ page, totalPages }: PaginationProps) {
  const [searchParams] = useSearchParams()

  if (totalPages <= 1) return null

  // Chỉ đổi phần sau dấu ? nên vẫn ở trang đang xem, danh mục và từ khóa cũng giữ nguyên.
  function pageUrl(newPage: number) {
    const params = new URLSearchParams(searchParams)
    params.set('page', String(newPage))
    return `?${params}`
  }

  const linkClass = 'rounded-md border border-brand bg-white px-4 py-2 text-brand-dark hover:bg-brand-light'

  return (
    <nav aria-label="Chuyển trang" className="mt-6 flex items-center justify-center gap-4">
      {page > 1 && (
        <Link to={pageUrl(page - 1)} className={linkClass}>
          Trang trước
        </Link>
      )}
      <span>
        Trang {page} / {totalPages}
      </span>
      {page < totalPages && (
        <Link to={pageUrl(page + 1)} className={linkClass}>
          Trang sau
        </Link>
      )}
    </nav>
  )
}
