import { Link, Navigate, Outlet, useLocation } from 'react-router'
import { useAuthStore, useIsStaff } from '../../authStore.ts'

// Lớp chặn của các trang quản trị, header và footer thì dùng chung với cả web trong Layout.
// Chặn ở đây chỉ để giao diện gọn, backend vẫn tự kiểm tra vai trò ở mỗi API.
export default function AdminLayout() {
  const session = useAuthStore((state) => state.session)
  const isStaff = useIsStaff()
  const location = useLocation()

  if (!session) {
    return <Navigate to="/login" state={{ from: location.pathname + location.search }} replace />
  }

  if (!isStaff) {
    return (
      <>
        <title>Không có quyền | ECLS</title>
        <h1 className="mb-4 text-2xl font-bold">Trang này chỉ dành cho nhân viên</h1>
        <Link to="/" className="text-brand-dark underline">
          Về trang sản phẩm
        </Link>
      </>
    )
  }

  return <Outlet />
}
