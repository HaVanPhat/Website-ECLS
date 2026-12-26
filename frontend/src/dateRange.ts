// Ngày ở đây luôn là chữ dạng "2026-12-26", giống ô chọn ngày của trình duyệt và giống backend.

// Ngày hôm nay ở Việt Nam, dù máy đang đặt múi giờ nào. 'sv-SE' (Thụy Điển) viết ngày đúng dạng năm-tháng-ngày.
export function getToday() {
  return new Date().toLocaleDateString('sv-SE', { timeZone: 'Asia/Ho_Chi_Minh' })
}

// days âm là lùi về trước. Tính theo giờ UTC để không bị lệch ngày.
export function addDays(date: string, days: number) {
  const result = new Date(`${date}T00:00:00Z`)
  result.setUTCDate(result.getUTCDate() + days)
  return result.toISOString().slice(0, 10)
}

// Các nút chọn nhanh. Tính cả hôm nay, nên 7 ngày là lùi lại 6 ngày.
export function getDatePresets() {
  const today = getToday()
  return [
    { label: '7 ngày', from: addDays(today, -6), to: today },
    { label: '30 ngày', from: addDays(today, -29), to: today },
    { label: 'Tháng này', from: `${today.slice(0, 8)}01`, to: today },
  ]
}
