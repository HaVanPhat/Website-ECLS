import { useState } from 'react'
import { formatPrice } from '../../format.ts'
import { getDailyPoints, getMonthlyPoints } from '../../revenuePoints.ts'
import type { DailyRevenue } from '../../types.ts'

// Khoảng 2 tháng. Dài hơn thì mỗi cột là một tháng, vì cột theo ngày sẽ mỏng tới mức khó nhìn.
const maxDailyColumns = 62

// Làm tròn lên số đẹp để ghi trên trục, ví dụ 370.000 thành 500.000.
function getAxisMax(maxRevenue: number) {
  // Số 1 có cùng số chữ số, ví dụ 370.000 thì là 100.000.
  const unit = 10 ** (String(Math.round(maxRevenue)).length - 1)
  return [1, 2, 5, 10].map((step) => step * unit).find((value) => value >= maxRevenue) ?? maxRevenue
}

// Biểu đồ cột vẽ bằng thẻ div: chiều cao cột là phần trăm so với mức cao nhất của trục.
// Chỉ gọi khi có ít nhất một ngày có doanh thu, vì chia cho 0 thì không ra chiều cao.
export default function RevenueChart({ days }: { days: DailyRevenue[] }) {
  // Cột đang rê chuột hoặc chạm vào. Chưa chọn cột nào thì hiện cột cao nhất.
  const [activeIndex, setActiveIndex] = useState<number | null>(null)

  const isDaily = days.length <= maxDailyColumns
  const unitName = isDaily ? 'ngày' : 'tháng'
  const points = isDaily ? getDailyPoints(days) : getMonthlyPoints(days)
  const bestPoint = points.reduce((best, point) => (point.revenue > best.revenue ? point : best))
  const axisMax = getAxisMax(bestPoint.revenue)
  const shownPoint = activeIndex === null ? bestPoint : points[activeIndex]

  return (
    <figure className="rounded-lg bg-white p-4 shadow-sm">
      <figcaption className="mb-6">
        <h2 className="font-semibold">Doanh thu từng {unitName}</h2>
        <p className="text-sm text-gray-600">
          {activeIndex === null && 'Cao nhất: '}
          {unitName} {shownPoint.label}, <strong className="text-gray-900">{formatPrice(shownPoint.revenue)}</strong>,{' '}
          {shownPoint.orderCount} đơn
        </p>
      </figcaption>

      {/* Trình đọc màn hình bỏ qua phần vẽ, vì bảng bên dưới có đủ các số này. */}
      <div aria-hidden="true" className="flex gap-2 text-xs text-gray-600">
        <div className="flex h-56 flex-col justify-between text-right whitespace-nowrap tabular-nums">
          {/* Nhích lên nửa dòng để chữ nằm ngang với vạch kẻ. */}
          {[axisMax, axisMax / 2, 0].map((value) => (
            <span key={value} className="-my-2">
              {formatPrice(value)}
            </span>
          ))}
        </div>
        <div className="min-w-0 flex-1">
          <div className="relative h-56 border-y border-gray-200" onPointerLeave={() => setActiveIndex(null)}>
            <div className="absolute inset-x-0 top-1/2 border-t border-gray-200" />
            <div className="relative flex h-full">
              {points.map((point, index) => (
                // Vùng rê chuột cao hết biểu đồ, nên cột thấp vẫn dễ trỏ vào.
                <div
                  key={point.label}
                  onPointerEnter={() => setActiveIndex(index)}
                  className="flex h-full min-w-0 flex-1 items-end justify-center px-px hover:bg-brand-light"
                >
                  <div
                    className="w-full max-w-6 rounded-t-sm bg-brand"
                    style={{ height: `${(point.revenue / axisMax) * 100}%` }}
                  />
                </div>
              ))}
            </div>
          </div>
          <div className="mt-1 flex justify-between">
            <span>{points[0].label}</span>
            {points.length > 1 && <span>{points[points.length - 1].label}</span>}
          </div>
        </div>
      </div>
    </figure>
  )
}
