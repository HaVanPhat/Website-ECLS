import { Link } from 'react-router'

export default function NotFoundPage() {
  return (
    <>
      <title>Không tìm thấy trang | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Không tìm thấy trang</h1>
      <Link to="/" className="text-brand-dark underline">
        Về trang sản phẩm
      </Link>
    </>
  )
}
