import { Link } from 'react-router'

export default function AboutPage() {
  return (
    <>
      <title>Giới thiệu | ECLS</title>
      <h1 className="mb-4 text-2xl font-bold">Giới thiệu</h1>
      <div className="space-y-6 rounded-lg bg-white p-4 shadow-sm md:p-6">
        <section>
          <h2 className="mb-2 text-lg font-semibold">Về website</h2>
          <p className="max-w-prose">
            Đây là bản demo của một đề tài thực tập, lấy ý tưởng từ nhu cầu của Trung tâm Hỗ trợ Thương mại điện tử và
            Logistics, Trường Đại học Kinh tế và Quản trị Kinh doanh. Website thử nghiệm cách đưa sản phẩm của các cơ
            sở sản xuất lên mạng và theo dõi đơn hàng từ lúc đặt tới lúc giao.
          </p>
        </section>

        <section>
          <h2 className="mb-2 text-lg font-semibold">Website làm được gì</h2>
          <ul className="max-w-prose list-disc space-y-1 pl-5">
            <li>Thương mại điện tử: xem và tìm sản phẩm, thêm vào giỏ, đặt hàng và trả tiền khi nhận.</li>
            <li>Logistics: chọn vị trí nhận hàng trên bản đồ và theo dõi trạng thái đơn.</li>
            <li>Quản lý: nhân viên cập nhật sản phẩm, tồn kho và xử lý đơn hàng.</li>
          </ul>
          <p className="mt-3 max-w-prose">Sản phẩm trên web là hàng mẫu, dùng để minh họa.</p>
        </section>

        {/* Có thông tin chính thức thì thay 3 chỗ "Chưa cập nhật" bên dưới. */}
        <section>
          <h2 className="mb-2 text-lg font-semibold">Liên hệ</h2>
          <ul className="space-y-1">
            <li>Địa chỉ: Chưa cập nhật</li>
            <li>Điện thoại: Chưa cập nhật</li>
            <li>Email: Chưa cập nhật</li>
          </ul>
        </section>

        <Link to="/" className="inline-block text-brand-dark underline">
          Xem sản phẩm
        </Link>
      </div>
    </>
  )
}
