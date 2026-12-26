import { useQuery } from '@tanstack/react-query'
import { Link, Navigate, useLocation } from 'react-router'
import { getProfile } from '../api.ts'
import { useAuthStore, useIsAdmin, useIsStaff } from '../authStore.ts'
import AvatarForm from '../components/AvatarForm.tsx'
import PasswordForm from '../components/PasswordForm.tsx'
import ProfileForm from '../components/ProfileForm.tsx'
import ProfileInfo from '../components/ProfileInfo.tsx'
import { formatDateOnly } from '../format.ts'

const cardClass = 'max-w-xl rounded-lg bg-white p-4 shadow-sm md:p-6'

type ProfilePageProps = {
  section: 'info' | 'settings'
}

// Trang cá nhân của người đang đăng nhập, vai trò nào cũng dùng được.
// Hai mục Thông tin và Cài đặt nằm trên thanh menu xanh (MainNav).
export default function ProfilePage({ section }: ProfilePageProps) {
  const session = useAuthStore((state) => state.session)
  const isStaff = useIsStaff()
  const isAdmin = useIsAdmin()
  const { pathname } = useLocation()
  const profileQuery = useQuery({
    // Có mã tài khoản trong tên dữ liệu, để đổi tài khoản thì không thấy thông tin của người trước.
    queryKey: ['profile', session?.user.id],
    queryFn: getProfile,
    enabled: session !== null,
  })

  if (!session) return <Navigate to="/login" state={{ from: pathname }} replace />

  const profile = profileQuery.data

  return (
    <>
      <title>{section === 'info' ? 'Trang cá nhân | ECLS' : 'Cài đặt tài khoản | ECLS'}</title>
      <h1 className="mb-4 text-2xl font-bold">{section === 'info' ? 'Trang cá nhân' : 'Cài đặt tài khoản'}</h1>

      {profileQuery.isPending && <p>Đang tải thông tin tài khoản...</p>}
      {profileQuery.isError && (
        <p role="alert" className="text-red-700">
          {profileQuery.error.message}
        </p>
      )}

      {profile && section === 'info' && (
        <ProfileInfo
          {...profile}
          role={isAdmin ? 'Admin' : isStaff ? 'Staff' : 'Customer'}
          joinedDate={formatDateOnly(profile.createdAt)}
        >
          {!isStaff && (
            <p className="mt-6 flex gap-6">
              <Link to="/orders" className="text-brand-dark underline">
                Đơn hàng của tôi
              </Link>
              <Link to="/addresses" className="text-brand-dark underline">
                Sổ địa chỉ
              </Link>
            </p>
          )}
        </ProfileInfo>
      )}

      {profile && section === 'settings' && (
        <div className="space-y-6">
          <section className={cardClass}>
            <h2 className="mb-4 text-lg font-semibold">Ảnh đại diện</h2>
            <AvatarForm profile={profile} />
          </section>
          <section className={cardClass}>
            <h2 className="mb-4 text-lg font-semibold">Thông tin cá nhân</h2>
            <ProfileForm profile={profile} />
          </section>
          <section className={cardClass}>
            <h2 className="mb-4 text-lg font-semibold">{profile.hasPassword ? 'Đổi mật khẩu' : 'Đặt mật khẩu'}</h2>
            <PasswordForm email={profile.email} hasPassword={profile.hasPassword} />
          </section>
        </div>
      )}
    </>
  )
}
