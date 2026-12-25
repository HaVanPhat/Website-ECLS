import { lazy, Suspense, useState } from 'react'
import { useFormContext } from 'react-hook-form'
import { getAddressAt } from '../api.ts'
import { joinAddress, type ReceiverForm } from '../receiverForm.ts'
import type { MapLocation } from '../types.ts'
import FormField from './FormField.tsx'

// lazy: chỉ tải thư viện bản đồ khi cần hiện bản đồ, để các trang khác không nặng thêm.
const PinMap = lazy(() => import('./PinMap.tsx'))

const buttonClass =
  'cursor-pointer rounded-md border border-brand px-3 py-2 text-sm text-brand-dark hover:bg-brand-light disabled:cursor-default disabled:opacity-60'

// Chọn địa chỉ nhận hàng: ghim trên bản đồ thì địa chỉ tự điền, hoặc tự nhập khi bản đồ không dùng được.
// Phải nằm trong FormProvider.
export default function LocationPicker() {
  const {
    register: field,
    watch,
    getValues,
    setValue,
    formState: { errors },
  } = useFormContext<ReceiverForm>()
  const address = watch('receiverAddress')
  const latitude = watch('latitude')
  const longitude = watch('longitude')
  const pin = latitude !== null && longitude !== null ? { latitude, longitude } : null

  // Địa chỉ có chữ mà không có ghim là địa chỉ trước đó khách tự nhập, nên mở sẵn ô nhập.
  const [isManual, setIsManual] = useState(address !== '' && pin === null)
  const [isLocating, setIsLocating] = useState(false)
  const [isFinding, setIsFinding] = useState(false)
  const [message, setMessage] = useState('')

  function switchToManual(newMessage: string) {
    // Gộp số nhà vào ô địa chỉ, vì lúc tự nhập chỉ còn một ô.
    setValue('receiverAddress', joinAddress(getValues('addressDetail'), getValues('receiverAddress')))
    setValue('addressDetail', '')
    setMessage(newMessage)
    setIsFinding(false)
    setIsManual(true)
  }

  function switchToMap() {
    setMessage('')
    setIsManual(false)
    // Có ghim thì lấy lại địa chỉ theo ghim, chưa có thì chờ khách ghim.
    if (pin) findAddress(pin)
    else setValue('receiverAddress', '')
  }

  async function findAddress(target: MapLocation) {
    // Xóa địa chỉ của chỗ cũ ngay, để không gửi nhầm trong lúc đang tìm.
    setValue('receiverAddress', '')
    setMessage('')
    setIsFinding(true)
    // Dịch vụ lỗi thì coi như không tìm được, khách tự nhập.
    const result = await getAddressAt(target).catch(() => null)

    // Trong lúc chờ, khách đã ghim chỗ khác hoặc đã tự nhập thì bỏ kết quả này.
    const isOutdated =
      getValues('latitude') !== target.latitude ||
      getValues('longitude') !== target.longitude ||
      getValues('receiverAddress') !== ''
    if (isOutdated) return

    if (result?.address) {
      setValue('receiverAddress', result.address, { shouldValidate: true })
      setIsFinding(false)
    } else {
      switchToManual('Chưa tìm được địa chỉ ở vị trí này. Bạn hãy tự nhập địa chỉ.')
    }
  }

  function changePin(newPin: MapLocation) {
    setValue('latitude', newPin.latitude)
    setValue('longitude', newPin.longitude)
    // Khách đang tự nhập thì ghim chỉ để chỉ chỗ, không ghi đè chữ khách đã gõ.
    if (!isManual) findAddress(newPin)
  }

  function removePin() {
    setValue('latitude', null)
    setValue('longitude', null)
  }

  function locateMe() {
    // Trình duyệt chỉ cho lấy vị trí trên localhost hoặc trang HTTPS.
    if (!navigator.geolocation) {
      setMessage('Trình duyệt này không lấy được vị trí. Bạn hãy bấm vào bản đồ để ghim.')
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
            ? 'Bạn chưa cho phép lấy vị trí. Bạn vẫn bấm vào bản đồ để ghim được.'
            : 'Không lấy được vị trí hiện tại. Bạn hãy bấm vào bản đồ để ghim.',
        )
      },
      { enableHighAccuracy: true, timeout: 10000 },
    )
  }

  const addressRules = {
    validate: (value: string) => {
      if (value.trim() !== '') return true
      if (isManual) return 'Vui lòng nhập địa chỉ nhận hàng.'
      return isFinding
        ? 'Đang tìm địa chỉ, bạn chờ một chút rồi bấm lại.'
        : 'Vui lòng ghim vị trí nhận hàng trên bản đồ hoặc tự nhập địa chỉ.'
    },
    maxLength: { value: 500, message: 'Địa chỉ tối đa 500 ký tự.' },
  }

  // role="status" để trình đọc màn hình đọc câu này khi nó thay đổi.
  const status = (
    <p role="status" className="text-sm text-gray-700">
      {isFinding ? 'Đang tìm địa chỉ...' : message}
    </p>
  )
  const map = (
    <Suspense fallback={<p>Đang tải bản đồ...</p>}>
      <PinMap pin={pin} onPinChange={changePin} />
    </Suspense>
  )

  if (isManual) {
    return (
      <div className="space-y-2">
        {status}
        <FormField
          key="manual"
          label="Địa chỉ nhận hàng"
          autoComplete="street-address"
          error={errors.receiverAddress?.message}
          {...field('receiverAddress', addressRules)}
        />
        {pin && (
          <>
            {map}
            <p className="text-sm text-gray-600">Ghim được lưu cùng địa chỉ. Ghim sai chỗ thì kéo lại hoặc bỏ ghim.</p>
          </>
        )}
        <div className="flex flex-wrap gap-2">
          <button type="button" onClick={switchToMap} className={buttonClass}>
            Chọn trên bản đồ
          </button>
          {pin && (
            <button type="button" onClick={removePin} className={buttonClass}>
              Bỏ ghim
            </button>
          )}
        </div>
      </div>
    )
  }

  return (
    <div className="space-y-2">
      <p className="font-medium">Địa chỉ nhận hàng</p>
      <div className="flex flex-wrap items-center gap-3">
        <button type="button" disabled={isLocating} onClick={locateMe} className={buttonClass}>
          {isLocating ? 'Đang lấy vị trí...' : 'Lấy vị trí hiện tại'}
        </button>
        <p className="text-sm text-gray-600">
          {pin ? 'Kéo ghim hoặc bấm vào bản đồ để chỉnh vị trí.' : 'hoặc bấm vào bản đồ để ghim.'}
        </p>
      </div>
      {map}

      {/* Ô ẩn để form vẫn kiểm tra và gửi địa chỉ lấy từ ghim. */}
      <input key="map" type="hidden" {...field('receiverAddress', addressRules)} />
      {address && <p className="rounded-md bg-brand-light p-3 font-medium">{address}</p>}
      {status}
      {errors.receiverAddress && (
        <p role="alert" className="text-sm text-red-700">
          {errors.receiverAddress.message}
        </p>
      )}

      {pin && (
        <FormField
          label="Số nhà, tầng, chỗ giao (không bắt buộc)"
          error={errors.addressDetail?.message}
          {...field('addressDetail', { maxLength: { value: 100, message: 'Phần này tối đa 100 ký tự.' } })}
        />
      )}
      <button
        type="button"
        onClick={() => switchToManual('')}
        className="cursor-pointer text-sm text-brand-dark underline"
      >
        Tự nhập địa chỉ
      </button>
    </div>
  )
}
