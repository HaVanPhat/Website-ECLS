import { Outlet } from 'react-router'
import { useIsAdmin } from '../../authStore.ts'

// Nằm trong AdminLayout, chặn thêm nhân viên thường ở các trang chỉ dành cho quản trị viên.
export default function AdminOnly() {
  const isAdmin = useIsAdmin()

  if (!isAdmin) {
    return (
      <>
        <title>Không có quyền | ECLS</title>
        <h1 className="text-2xl font-bold">Trang này chỉ dành cho quản trị viên</h1>
      </>
    )
  }

  return <Outlet />
}
