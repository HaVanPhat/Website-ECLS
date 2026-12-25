import L from 'leaflet'
import markerIcon2x from 'leaflet/dist/images/marker-icon-2x.png'
import markerIcon from 'leaflet/dist/images/marker-icon.png'
import markerShadow from 'leaflet/dist/images/marker-shadow.png'
import 'leaflet/dist/leaflet.css'
import { useEffect } from 'react'
import { MapContainer, Marker, TileLayer, useMap, useMapEvents } from 'react-leaflet'
import type { MapLocation } from '../types.ts'

type PinMapProps = {
  // null nghĩa là chưa ghim vị trí nào.
  pin: MapLocation | null
  onPinChange: (pin: MapLocation) => void
}

// Chưa có ghim thì mở bản đồ ở Thái Nguyên.
const defaultCenter: [number, number] = [21.5942, 105.8482]

// Vite đổi tên file ảnh khi build, nên phải chỉ rõ ảnh ghim, Leaflet không tự tìm được.
const pinIcon = L.icon({
  iconUrl: markerIcon,
  iconRetinaUrl: markerIcon2x,
  shadowUrl: markerShadow,
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  shadowSize: [41, 41],
})

// Giữ 6 số lẻ, đúng bằng số lẻ database lưu. wrap đưa kinh độ về -180 đến 180 khi khách kéo bản đồ qua hết một vòng.
function toLocation(position: L.LatLng): MapLocation {
  const { lat, lng } = position.wrap()
  return { latitude: Number(lat.toFixed(6)), longitude: Number(lng.toFixed(6)) }
}

// Phần này phải nằm trong MapContainer thì mới gọi được useMap và useMapEvents.
function MapBehavior({ pin, onPinChange }: PinMapProps) {
  const map = useMap()
  useMapEvents({ click: (event) => onPinChange(toLocation(event.latlng)) })

  // Ghim nằm ngoài vùng đang xem (ví dụ vừa lấy vị trí hiện tại) thì đưa bản đồ tới đó.
  // Còn khi khách tự kéo ghim trong vùng đang xem thì giữ yên bản đồ.
  useEffect(() => {
    if (pin && !map.getBounds().contains([pin.latitude, pin.longitude])) {
      map.setView([pin.latitude, pin.longitude], 17)
    }
  }, [map, pin])

  return null
}

export default function PinMap({ pin, onPinChange }: PinMapProps) {
  return (
    // isolate giữ các lớp của bản đồ không đè lên phần khác của trang.
    <MapContainer
      center={pin ? [pin.latitude, pin.longitude] : defaultCenter}
      zoom={pin ? 17 : 13}
      className="isolate h-96 rounded-md border border-gray-300 md:h-[30rem]"
    >
      {/* Giấy phép của OpenStreetMap bắt buộc hiện dòng ghi nguồn này trên bản đồ. */}
      <TileLayer
        url="https://tile.openstreetmap.org/{z}/{x}/{y}.png"
        maxZoom={19}
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
      />
      <MapBehavior pin={pin} onPinChange={onPinChange} />
      {pin && (
        <Marker
          position={[pin.latitude, pin.longitude]}
          icon={pinIcon}
          alt="Vị trí nhận hàng"
          draggable
          eventHandlers={{ dragend: (event) => onPinChange(toLocation(event.target.getLatLng())) }}
        />
      )}
    </MapContainer>
  )
}
