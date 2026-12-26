import { useQuery } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { findStaffCandidates } from '../../api.ts'
import type { StaffCandidate } from '../../types.ts'
import StaffCandidateItem from './StaffCandidateItem.tsx'

type StaffPromotePanelProps = {
  onPromoted: (candidate: StaffCandidate) => void
  onClose: () => void
}

// Tìm một khách đã có tài khoản để đưa lên nhân viên.
export default function StaffPromotePanel({ onPromoted, onClose }: StaffPromotePanelProps) {
  const [search, setSearch] = useState('')
  const candidatesQuery = useQuery({
    queryKey: ['staff-candidates', search],
    queryFn: () => findStaffCandidates(search),
    // Chưa gõ gì thì chưa gọi API.
    enabled: search !== '',
    // Luôn hỏi lại backend, vì người trong kết quả cũ có thể vừa được đưa lên.
    gcTime: 0,
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setSearch(String(new FormData(event.currentTarget).get('search')).trim())
  }

  return (
    <div className="max-w-xl rounded-lg bg-white p-4 shadow-sm">
      <form onSubmit={handleSubmit} role="search">
        <label htmlFor="candidate-search" className="mb-1 block font-medium">
          Tìm khách theo email hoặc họ tên
        </label>
        <div className="flex">
          <input
            id="candidate-search"
            name="search"
            type="search"
            required
            maxLength={100}
            className="min-w-0 flex-1 rounded-l-md border border-gray-300 px-3 py-2"
          />
          <button type="submit" className="cursor-pointer rounded-r-md bg-brand px-4 py-2 text-white hover:bg-brand-dark">
            Tìm
          </button>
        </div>
      </form>

      <div className="my-3">
        {candidatesQuery.isLoading && <p>Đang tìm...</p>}
        {candidatesQuery.isError && (
          <p role="alert" className="text-red-700">
            {candidatesQuery.error.message}
          </p>
        )}
        {candidatesQuery.data?.length === 0 && <p>Không tìm thấy khách nào phù hợp.</p>}
        {candidatesQuery.data && candidatesQuery.data.length > 0 && (
          <>
            <ul className="divide-y divide-gray-200">
              {candidatesQuery.data.map((candidate) => (
                <StaffCandidateItem key={candidate.id} candidate={candidate} onPromoted={onPromoted} />
              ))}
            </ul>
            <p className="text-sm text-gray-600">Hiện tối đa 10 người. Chưa thấy thì gõ email đầy đủ hơn.</p>
          </>
        )}
      </div>

      <button
        type="button"
        onClick={onClose}
        className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand"
      >
        Đóng
      </button>
    </div>
  )
}
