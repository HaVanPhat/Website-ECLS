import { useQuery } from '@tanstack/react-query'
import { Link, Navigate, useParams } from 'react-router'
import { getAccount } from '../../api.ts'
import { useAuthStore } from '../../authStore.ts'
import AccountSettings from '../../components/admin/AccountSettings.tsx'
import ProfileInfo from '../../components/ProfileInfo.tsx'
import { formatDateOnly } from '../../format.ts'

type AdminAccountDetailPageProps = {
  section: 'info' | 'settings'
}

// Trang cá nhân của một tài khoản, mở từ danh sách tài khoản.
// Mục Cài đặt nằm trong AdminOnly ở router.tsx, nên chỉ quản trị viên mở được.
export default function AdminAccountDetailPage({ section }: AdminAccountDetailPageProps) {
  const { id = '' } = useParams()
  const myId = useAuthStore((state) => state.session?.user.id)
  const accountQuery = useQuery({
    // Bắt đầu bằng "admin-accounts" để khóa hay đổi vai trò xong thì trang này cũng tải lại cùng danh sách.
    queryKey: ['admin-accounts', 'detail', id],
    queryFn: () => getAccount(id),
  })

  // Tài khoản của chính mình thì mở trang cá nhân thật, nơi sửa được.
  if (id === String(myId)) return <Navigate to={section === 'info' ? '/profile' : '/profile/settings'} replace />

  const account = accountQuery.data

  return (
    <>
      <title>{section === 'info' ? 'Trang cá nhân | ECLS' : 'Cài đặt tài khoản | ECLS'}</title>
      <Link to="/admin/accounts" className="text-brand-dark underline">
        Về danh sách tài khoản
      </Link>
      <h1 className="mt-3 mb-4 text-2xl font-bold wrap-anywhere">
        {section === 'info' ? 'Trang cá nhân' : `Cài đặt tài khoản ${account?.fullName ?? ''}`}
      </h1>

      {accountQuery.isPending && <p>Đang tải tài khoản...</p>}
      {accountQuery.isError && (
        <p role="alert" className="text-red-700">
          {accountQuery.error.message}
        </p>
      )}

      {account && section === 'info' && (
        <ProfileInfo {...account} joinedDate={formatDateOnly(account.createdAt)}>
          {account.status === 'Locked' && <p className="mt-6 font-medium text-red-700">Tài khoản đang bị khóa.</p>}
        </ProfileInfo>
      )}
      {/* Có key để sang tài khoản khác thì phần xác nhận bắt đầu lại từ đầu. */}
      {account && section === 'settings' && <AccountSettings key={account.id} account={account} />}
    </>
  )
}
