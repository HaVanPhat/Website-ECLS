import { lazy, Suspense, useRef, useState } from 'react'
import { useFormContext } from 'react-hook-form'
import { findLocation, getAddressAt } from '../api.ts'
import type { MapLocation, SaveAddressRequest } from '../types.ts'
import FormField from './FormField.tsx'

// lazy: chỉ tải thư viện bản đồ khi cần hiện bản đồ, để các trang khác không nặng thêm.
const PinMap = lazy(() => import('./PinMap.tsx'))

const linkClass = 'cursor-pointer text-left text-sm text-brand-dark underline'

// Ô địa chỉ và bản đồ luôn khớp nhau: ghim thì địa chỉ tự điền, gõ địa chỉ thì ghim nhảy theo.
// Không bị lặp vòng, vì setValue của React Hook Form không gọi lại onChange và onBlur của ô nhập.
// Phải nằm trong FormProvider.
export default function LocationPicker() {
  const {
    register: field,
    watch,
    getValues,
    setValue,
    formState: { errors },
  } = useFormContext<SaveAddressRequest>()
  const latitude = watch('latitude')
  const longitude = watch('longitude')
  const pin = latitude !== null && longitude !== null ? { latitude, longitude } : null

  // useRef giữ giá trị giữa các lần vẽ lại, đổi nó thì không làm vẽ lại như useState.
  // Địa chỉ mà ghim đang chỉ tới. Địa chỉ mới vẫn chứa nó (khách chỉ thêm số nhà) thì ghim còn đúng.
  const pinnedAddress = useRef(getValues('receiverAddress'))
  // Địa chỉ đã tìm lần gần nhất, để rời ô mà không sửa gì thì không tìm lại.
  const searchedAddress = useRef(getValues('receiverAddress'))
  // Chữ khách đã gõ, để lấy lại được nếu bị ghim ghi đè.
  const typedAddress = useRef(getValues('receiverAddress'))
  const [replacedAddress, setReplacedAddress] = useState('')

  const [isLocating, setIsLocating] = useState(false)
  const [busyText, setBusyText] = useState('')
  const [message, setMessage] = useState('')

  function setPin(newPin: MapLocation | null) {
    setValue('latitude', newPin?.latitude ?? null)
    setValue('longitude', newPin?.longitude ?? null)
  }

  // Khách ghim trên bản đồ: tìm địa chỉ rồi điền vào ô.
  async function changePin(newPin: MapLocation) {
    if (typedAddress.current) setReplacedAddress(typedAddress.current)
    typedAddress.current = ''
    // Xóa địa chỉ của chỗ cũ ngay, để không gửi nhầm trong lúc đang tìm.
    setValue('receiverAddress', '')
    // Để trống nghĩa là lúc này khách gõ gì thì ghim cũng giữ nguyên.
    pinnedAddress.current = ''
    setPin(newPin)
    setMessage('')
    setBusyText('Đang tìm địa chỉ...')

    // Dịch vụ lỗi thì coi như không tìm được, khách tự gõ.
    const result = await getAddressAt(newPin).catch(() => null)
    // Trong lúc chờ, khách đã ghim chỗ khác thì bỏ kết quả này, lần tìm sau sẽ lo.
    if (getValues('latitude') !== newPin.latitude || getValues('longitude') !== newPin.longitude) return
    setBusyText('')
    // Khách đã kịp tự gõ thì giữ chữ của khách.
    if (getValues('receiverAddress') !== '') return

    if (result?.address) {
      pinnedAddress.current = result.address
      searchedAddress.current = result.address
      setValue('receiverAddress', result.address, { shouldValidate: true })
      setMessage('Có thể thêm số nhà, tầng vào đầu ô địa chỉ, ghim vẫn giữ nguyên.')
    } else {
      setMessage('Chưa tìm được địa chỉ ở vị trí này. Bạn hãy gõ địa chỉ, ghim vẫn giữ nguyên.')
    }
  }

  function handleTyping(newAddress: string) {
    typedAddress.current = newAddress
    setMessage('')
    // Địa chỉ đã khác thì bỏ ghim ngay, để không lưu vị trí cũ kèm địa chỉ mới.
    if (!newAddress.includes(pinnedAddress.current)) {
      setPin(null)
      setBusyText('')
    }
  }

  // Khách gõ địa chỉ xong: tìm vị trí rồi ghim, giữ nguyên chữ khách gõ.
  // Chỉ tìm khi rời ô hoặc bấm Enter, vì Nominatim cấm tìm theo từng phím gõ.
  async function searchTypedAddress() {
    const address = getValues('receiverAddress')
    // Khách vừa gõ địa chỉ cho chỗ đã ghim: từ giờ ghim đi với địa chỉ này, sửa khác đi thì tìm lại.
    if (getValues('latitude') !== null && pinnedAddress.current === '') pinnedAddress.current = address
    if (getValues('latitude') !== null || address.trim() === '' || address === searchedAddress.current) return

    searchedAddress.current = address
    setMessage('')
    setBusyText('Đang tìm vị trí trên bản đồ...')
    const result = await findLocation(address).catch(() => null)
    // Trong lúc chờ, khách đã sửa tiếp hoặc đã tự ghim thì bỏ kết quả này.
    if (getValues('receiverAddress') !== address || getValues('latitude') !== null) return

    setBusyText('')
    if (result?.location) {
      pinnedAddress.current = address
      setPin(result.location)
      setMessage('Đã ghim gần địa chỉ này. Bạn hãy xem ghim đã đúng chỗ chưa.')
    } else {
      setMessage('Không tìm thấy địa chỉ này trên bản đồ. Bạn vẫn dùng được địa chỉ đã gõ, hoặc bấm vào bản đồ để ghim.')
    }
  }

  // Lấy lại chữ khách đã gõ mà không đổi ghim, ví dụ khi bản đồ không biết tên ngõ.
  function restoreTypedAddress() {
    pinnedAddress.current = replacedAddress
    searchedAddress.current = replacedAddress
    typedAddress.current = replacedAddress
    setValue('receiverAddress', replacedAddress, { shouldValidate: true })
    setReplacedAddress('')
    setBusyText('')
    setMessage('')
  }

  function locateMe() {
    // Trình duyệt chỉ cho lấy vị trí trên localhost hoặc trang HTTPS.
    if (!navigator.geolocation) {
      setMessage('Trình duyệt này không lấy được vị trí. Bạn hãy bấm vào bản đồ hoặc gõ địa chỉ.')
      return
    }

    setIsLocating(true)
    setMessage('')
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        setIsLocating(false)
        changePin({
          latitude: Number(coords.latitude.toFixed(6)),
          longitude: Number(coords.longitude.toFixed(6)),
        })
      },
      (error) => {
        setIsLocating(false)
        setMessage(
          error.code === error.PERMISSION_DENIED
            ? 'Bạn chưa cho phép lấy vị trí. Bạn vẫn bấm vào bản đồ hoặc gõ địa chỉ được.'
            : 'Không lấy được vị trí hiện tại. Bạn hãy bấm vào bản đồ hoặc gõ địa chỉ.',
        )
      },
      { enableHighAccuracy: true, timeout: 10000 },
    )
  }

  const addressField = field('receiverAddress', {
    validate: (value) =>
      value.trim() !== '' ||
      (busyText ? 'Đang tìm địa chỉ, bạn chờ một chút rồi bấm lại.' : 'Vui lòng gõ địa chỉ hoặc ghim trên bản đồ.'),
    maxLength: { value: 500, message: 'Địa chỉ tối đa 500 ký tự.' },
  })

  return (
    <div className="space-y-2">
      <FormField
        label="Địa chỉ nhận hàng"
        autoComplete="street-address"
        placeholder="Gõ địa chỉ, hoặc bấm vào bản đồ để tự điền"
        error={errors.receiverAddress?.message}
        {...addressField}
        onChange={(event) => {
          addressField.onChange(event)
          handleTyping(event.target.value)
        }}
        onBlur={(event) => {
          addressField.onBlur(event)
          searchTypedAddress()
        }}
        onKeyDown={(event) => {
          // Enter ở ô này là tìm trên bản đồ, không phải gửi form hay đặt hàng.
          if (event.key !== 'Enter') return
          event.preventDefault()
          searchTypedAddress()
        }}
      />

      {/* min-h giữ sẵn chỗ, để câu này hiện ra không đẩy nút bên dưới lệch đi lúc khách đang bấm. */}
      <p role="status" className="min-h-10 text-sm text-gray-700 md:min-h-5">
        {busyText || message}
      </p>
      {replacedAddress && (
        <button type="button" onClick={restoreTypedAddress} className={linkClass}>
          Dùng lại địa chỉ đã gõ: {replacedAddress}
        </button>
      )}

      <button
        type="button"
        disabled={isLocating}
        onClick={locateMe}
        className="block cursor-pointer rounded-md border border-brand px-3 py-2 text-sm text-brand-dark hover:bg-brand-light disabled:cursor-default disabled:opacity-60"
      >
        {isLocating ? 'Đang lấy vị trí...' : 'Lấy vị trí hiện tại'}
      </button>
      <Suspense fallback={<p>Đang tải bản đồ...</p>}>
        <PinMap pin={pin} onPinChange={changePin} />
      </Suspense>
      <p className="text-sm text-gray-600">Bấm vào bản đồ hoặc kéo ghim để đổi vị trí. Địa chỉ sẽ tự điền theo.</p>
    </div>
  )
}
