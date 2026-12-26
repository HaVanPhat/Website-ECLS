import { formatDate } from './format.ts'
import type { DailyRevenue } from './types.ts'

// Một cột của biểu đồ, là một ngày hoặc một tháng.
export type RevenuePoint = {
  label: string
  revenue: number
  orderCount: number
}

export function getDailyPoints(days: DailyRevenue[]): RevenuePoint[] {
  return days.map((day) => ({ label: formatDate(day.date), revenue: day.revenue, orderCount: day.orderCount }))
}

// Cộng các ngày cùng tháng thành một cột. Các ngày đã xếp theo thứ tự, nên tháng cũng đúng thứ tự.
export function getMonthlyPoints(days: DailyRevenue[]): RevenuePoint[] {
  const points: RevenuePoint[] = []
  for (const day of days) {
    // "2026-12-26" lấy phần "2026-12", rồi đổi thành "12/2026".
    const label = formatDate(day.date.slice(0, 7))
    const lastPoint = points.at(-1)
    if (lastPoint?.label === label) {
      lastPoint.revenue += day.revenue
      lastPoint.orderCount += day.orderCount
    } else {
      points.push({ label, revenue: day.revenue, orderCount: day.orderCount })
    }
  }
  return points
}
