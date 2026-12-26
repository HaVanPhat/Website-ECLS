import { Link } from 'react-router'
import { roleLabels } from '../../accountLabels.ts'
import { activityLabels } from '../../activityLabels.ts'
import { formatDateTime } from '../../format.ts'
import type { Activity } from '../../types.ts'

type ActivityRowProps = {
  activity: Activity
}

// Đơn hàng và sản phẩm có trang riêng nên bấm vào xem được. Các hành động khác trả về null.
function getTargetUrl({ action, targetId }: Activity) {
  if (action.startsWith('Order')) return `/admin/orders/${targetId}`
  if (action.startsWith('Product') || action.startsWith('Variant')) return `/admin/products/${targetId}`
  return null
}

export default function ActivityRow({ activity }: ActivityRowProps) {
  const targetUrl = getTargetUrl(activity)
  // Đơn hàng không có mô tả, chỉ có mã đơn.
  const text = activity.detail ?? (activity.action.startsWith('Order') ? `Đơn #${activity.targetId}` : '')

  return (
    <tr>
      <td className="px-4 py-3 whitespace-nowrap">{formatDateTime(activity.createdAt)}</td>
      <td className="px-4 py-3">
        <p className="max-w-60 truncate font-semibold" title={activity.userName}>
          {activity.userName}
        </p>
        <p className="max-w-60 truncate text-sm text-gray-600" title={activity.userEmail}>
          {activity.userEmail}
        </p>
      </td>
      <td className="px-4 py-3 whitespace-nowrap">{roleLabels[activity.userRole]}</td>
      <td className="px-4 py-3 whitespace-nowrap">{activityLabels[activity.action]}</td>
      <td className="min-w-60 px-4 py-3 wrap-anywhere">
        {targetUrl ? (
          <Link to={targetUrl} className="text-brand-dark underline">
            {text}
          </Link>
        ) : (
          text
        )}
      </td>
    </tr>
  )
}
