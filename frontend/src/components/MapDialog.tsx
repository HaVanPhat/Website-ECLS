import { lazy, Suspense, type RefObject } from 'react'
import type { MapLocation } from '../types.ts'

// lazy: chỉ tải thư viện bản đồ khi mở cửa sổ, để các trang khác không nặng thêm.
const PinMap = lazy(() => import('./PinMap.tsx'))

// Những gì khách đang chọn trong cửa sổ, chưa đưa vào form.
export type MapDraft = {
  pin: MapLocation | null
  // Chỗ cần đưa bản đồ tới, ví dụ vị trí hiện tại vừa lấy được.
  focus: MapLocation | null
  address: string
  // Có chữ nghĩa là đang chờ kết quả, chưa bấm OK được.
  busyText: string
  message: string
}

type MapDialogProps = {
  ref: RefObject<HTMLDialogElement | null>
  isOpen: boolean
  draft: MapDraft
  onPinChange: (pin: MapLocation) => void
  onConfirm: () => void
  onClose: () => void
}

// Cửa sổ bản đồ. Nơi dùng mở nó bằng ref.current.showModal().
export default function MapDialog({ ref, isOpen, draft, onPinChange, onConfirm, onClose }: MapDialogProps) {
  return (
    <dialog
      ref={ref}
      onClose={onClose}
      aria-labelledby="map-dialog-title"
      className="m-auto w-[calc(100%-1rem)] max-w-5xl rounded-md bg-white p-4 text-gray-900 backdrop:bg-black/50"
    >
      {/* Chỉ vẽ bản đồ khi cửa sổ đã mở, vì Leaflet cần biết kích thước khung. */}
      {isOpen && (
        <div className="space-y-3">
          <h2 id="map-dialog-title" className="text-lg font-semibold">
            Chọn vị trí nhận hàng
          </h2>
          <p className="text-sm text-gray-600">Bấm vào bản đồ hoặc kéo ghim để đổi vị trí.</p>
          <Suspense fallback={<p className="h-[55dvh]">Đang tải bản đồ...</p>}>
            <PinMap pin={draft.pin} focus={draft.focus} onPinChange={onPinChange} />
          </Suspense>
          {/* min-h giữ sẵn chỗ, để chữ hiện ra không đẩy 2 nút bên dưới lệch đi. */}
          <div role="status" className="min-h-16 text-sm">
            {draft.address && <p className="font-medium">{draft.address}</p>}
            <p className="text-gray-700">{draft.busyText || draft.message}</p>
          </div>
          <div className="flex gap-3">
            <button
              type="button"
              disabled={!draft.pin || draft.busyText !== ''}
              onClick={() => {
                onConfirm()
                ref.current?.close()
              }}
              className="cursor-pointer rounded-md bg-brand px-6 py-2 font-medium text-white hover:bg-brand-dark disabled:cursor-default disabled:opacity-60"
            >
              OK
            </button>
            <button
              type="button"
              onClick={() => ref.current?.close()}
              className="cursor-pointer rounded-md border border-gray-300 px-6 py-2 hover:bg-gray-50"
            >
              Thoát
            </button>
          </div>
        </div>
      )}
    </dialog>
  )
}
