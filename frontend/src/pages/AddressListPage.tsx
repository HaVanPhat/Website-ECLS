import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { Navigate } from 'react-router'
import { getAddresses } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import AddressForm from '../components/AddressForm.tsx'
import AddressItem from '../components/AddressItem.tsx'

export default function AddressListPage() {
  const session = useAuthStore((state) => state.session)
  // Mỗi lúc chỉ mở một form: 'new' là thêm mới, số là mã địa chỉ đang sửa, null là không mở.
  const [editing, setEditing] = useState<number | 'new' | null>(null)

  const addressesQuery = useQuery({
    // Có mã tài khoản trong tên dữ liệu, để đổi tài khoản thì không thấy sổ của người trước.
    queryKey: ['addresses', session?.user.id],
    queryFn: getAddresses,
    enabled: session !== null,
  })

  if (!session) return <Navigate to="/login" state={{ from: '/addresses' }} replace />

  const closeForm = () => setEditing(null)

  return (
    <>
      <title>Địa chỉ của tôi | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Địa chỉ của tôi</h1>

      {addressesQuery.isPending && <p>Đang tải sổ địa chỉ...</p>}
      {addressesQuery.isError && (
        <p role="alert" className="text-red-700">
          {addressesQuery.error.message}
        </p>
      )}

      {addressesQuery.data && (
        <div className="space-y-3">
          {editing === 'new' ? (
            <AddressForm onClose={closeForm} />
          ) : (
            <button
              type="button"
              onClick={() => setEditing('new')}
              className="cursor-pointer rounded-md bg-brand px-6 py-3 font-medium text-white hover:bg-brand-dark"
            >
              Thêm địa chỉ mới
            </button>
          )}

          {addressesQuery.data.length === 0 && editing !== 'new' && (
            <p>Chưa có địa chỉ nào. Thêm một địa chỉ để lần sau đặt hàng không phải nhập lại.</p>
          )}

          <ul className="space-y-3">
            {addressesQuery.data.map((address) =>
              editing === address.id ? (
                <li key={address.id}>
                  <AddressForm address={address} onClose={closeForm} />
                </li>
              ) : (
                <AddressItem key={address.id} address={address} onEdit={() => setEditing(address.id)} />
              ),
            )}
          </ul>
        </div>
      )}
    </>
  )
}
