import type { ReactNode } from 'react'
import { roleLabels } from '../accountLabels.ts'
import type { AccountRole } from '../types.ts'
import Avatar from './Avatar.tsx'

type ProfileInfoProps = {
  fullName: string
  // Trang cho người khác xem thì không có email và vai trò.
  email?: string
  role?: AccountRole
  avatarUrl: string | null
  bio: string | null
  // Ngày tham gia, đã đổi sang dạng "26/12/2026".
  joinedDate: string
  // Phần thêm ở cuối, ví dụ trạng thái khóa hoặc đường dẫn tới đơn hàng.
  children?: ReactNode
}

// Mục Thông tin, dùng chung cho trang của mình, trang mở từ quản trị và trang cho người khác xem. Chỉ để xem.
export default function ProfileInfo({ fullName, email, role, avatarUrl, bio, joinedDate, children }: ProfileInfoProps) {
  return (
    <div className="max-w-xl rounded-lg bg-white p-4 shadow-sm md:p-6">
      <div className="mb-6 flex flex-wrap items-center gap-4">
        <Avatar avatarUrl={avatarUrl} fullName={fullName} />
        <div className="min-w-0 flex-1 wrap-anywhere">
          <p className="text-xl font-bold">{fullName}</p>
          {role && <p className="text-gray-600">{roleLabels[role]}</p>}
        </div>
      </div>
      <dl className="space-y-3 wrap-anywhere">
        <div>
          <dt className="text-sm text-gray-600">Giới thiệu</dt>
          {/* whitespace-pre-line giữ chỗ xuống dòng mà người dùng đã gõ. */}
          <dd className="whitespace-pre-line">{bio ?? 'Chưa có giới thiệu.'}</dd>
        </div>
        {email && (
          <div>
            <dt className="text-sm text-gray-600">Email</dt>
            <dd className="font-medium">{email}</dd>
          </div>
        )}
        <div>
          <dt className="text-sm text-gray-600">Tham gia từ</dt>
          <dd className="font-medium">{joinedDate}</dd>
        </div>
      </dl>
      {children}
    </div>
  )
}
