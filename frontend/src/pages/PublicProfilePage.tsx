import { useQuery } from '@tanstack/react-query'
import { Link, Navigate, useParams } from 'react-router'
import { getPublicProfile } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import ProductImage from '../components/ProductImage.tsx'
import ProfileInfo from '../components/ProfileInfo.tsx'
import { formatDate } from '../format.ts'

// Trang cá nhân của một khách, cho người khác xem. Backend chỉ gửi những gì được phép thấy.
export default function PublicProfilePage() {
  const { id = '' } = useParams()
  const session = useAuthStore((state) => state.session)
  const profileQuery = useQuery({
    queryKey: ['public-profile', id],
    queryFn: () => getPublicProfile(id),
    enabled: session !== null,
  })

  if (!session) return <Navigate to="/login" state={{ from: `/users/${id}` }} replace />

  const profile = profileQuery.data

  return (
    <>
      <title>Trang cá nhân | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Trang cá nhân</h1>

      {profileQuery.isPending && <p>Đang tải trang cá nhân...</p>}
      {profileQuery.isError && (
        <p role="alert" className="text-red-700">
          {profileQuery.error.message}
        </p>
      )}

      {profile && (
        <>
          <ProfileInfo {...profile} joinedDate={formatDate(profile.joinedOn)} />
          {/* null là chủ trang không cho xem, khi đó không hiện gì. */}
          {profile.purchases && (
            <section className="mt-6">
              <h2 className="mb-3 text-lg font-semibold">Sản phẩm đã mua</h2>
              {profile.purchases.length === 0 && <p>Chưa có sản phẩm nào.</p>}
              <ul className="grid grid-cols-2 gap-4 md:grid-cols-4">
                {profile.purchases.map((product) => (
                  <li key={product.productId}>
                    <Link
                      to={`/products/${product.productId}`}
                      className="block h-full rounded-lg bg-white p-3 shadow-sm hover:shadow-md"
                    >
                      <ProductImage imageUrl={product.imageUrl} name={product.name} />
                      <p className="mt-3 font-semibold wrap-anywhere">{product.name}</p>
                      <p className="text-sm text-gray-600">Mua ngày {formatDate(product.purchasedOn)}</p>
                    </Link>
                  </li>
                ))}
              </ul>
            </section>
          )}
        </>
      )}
    </>
  )
}
