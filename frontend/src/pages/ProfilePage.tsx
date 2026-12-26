import { Link, Navigate } from 'react-router'
import { useAuthStore } from '../authStore.ts'

// Chỉ để xem. Thông tin lấy từ lần đăng nhập, vì chưa có API sửa hồ sơ.
export default function ProfilePage() {
  const session = useAuthStore((state) => state.session)

  if (!session) return <Navigate to="/login" state={{ from: '/profile' }} replace />

  const { fullName, email, roles } = session.user
  const roleName = roles.includes('Admin') ? 'Quản trị viên' : roles.includes('Staff') ? 'Nhân viên' : 'Khách hàng'

  return (
    <>
      <title>Trang cá nhân | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Trang cá nhân</h1>
      <div className="max-w-xl rounded-lg bg-white p-4 shadow-sm md:p-6">
        <dl className="space-y-3 wrap-anywhere">
          <div>
            <dt className="text-sm text-gray-600">Họ tên</dt>
            <dd className="font-medium">{fullName}</dd>
          </div>
          <div>
            <dt className="text-sm text-gray-600">Email</dt>
            <dd className="font-medium">{email}</dd>
          </div>
          <div>
            <dt className="text-sm text-gray-600">Loại tài khoản</dt>
            <dd className="font-medium">{roleName}</dd>
          </div>
        </dl>
        {roles.includes('Customer') && (
          <p className="mt-6 flex gap-6">
            <Link to="/orders" className="text-brand-dark underline">
              Đơn hàng của tôi
            </Link>
            <Link to="/addresses" className="text-brand-dark underline">
              Sổ địa chỉ
            </Link>
          </p>
        )}
      </div>
    </>
  )
}
