import { useRef, useState } from 'react'
import { useFormContext } from 'react-hook-form'
import { findLocation, getAddressAt } from '../api.ts'
import type { MapLocation, SaveAddressRequest } from '../types.ts'
import FormField from './FormField.tsx'
import MapDialog, { type MapDraft } from './MapDialog.tsx'

const buttonClass =
  'cursor-pointer rounded-md border border-brand px-3 py-2 text-sm text-brand-dark hover:bg-brand-light'

const emptyDraft: MapDraft = { pin: null, focus: null, address: '', busyText: '', message: '' }

// Ô địa chỉ và 2 nút mở cửa sổ bản đồ. Chọn trong cửa sổ chỉ là bản nháp, bấm OK mới điền vào form.
// Phải nằm trong FormProvider.
export default function LocationPicker() {
  const {
    register: field,
    watch,
    getValues,
    setValue,
    formState: { errors },
  } = useFormContext<SaveAddressRequest>()
  const hasPin = watch('latitude') !== null

  const dialogRef = useRef<HTMLDialogElement>(null)
  const [isOpen, setIsOpen] = useState(false)
  const [draft, setDraft] = useState<MapDraft>(emptyDraft)
  // useRef giữ giá trị giữa các lần vẽ lại, đổi nó thì không làm vẽ lại như useState.
  // Số thứ tự của việc đang chờ (tìm địa chỉ, lấy vị trí). Có việc mới hơn thì bỏ kết quả của việc cũ.
  const latestTask = useRef(0)

  // Địa chỉ mà ghim đang chỉ tới. Địa chỉ mới vẫn chứa nó (khách chỉ thêm số nhà) thì ghim còn đúng.
  const pinnedAddress = useRef(getValues('receiverAddress'))
  // Chữ khách đã gõ, để lấy lại được nếu bị địa chỉ trên bản đồ ghi đè.
  const typedAddress = useRef(getValues('receiverAddress'))
  const [replacedAddress, setReplacedAddress] = useState('')

  function handleTyping(newAddress: string) {
    typedAddress.current = newAddress
    // Địa chỉ đã khác thì bỏ ghim ngay, để không lưu vị trí cũ kèm địa chỉ mới.
    if (!newAddress.includes(pinnedAddress.current)) {
      setValue('latitude', null)
      setValue('longitude', null)
    }
  }

  // Khách vừa gõ địa chỉ cho chỗ đã ghim mà bản đồ không biết tên: từ giờ ghim đi với địa chỉ này.
  function handleBlur() {
    if (pinnedAddress.current === '') pinnedAddress.current = getValues('receiverAddress')
  }

  // Mở cửa sổ với đúng ghim và địa chỉ đang có trong form.
  function openDialog() {
    const { latitude, longitude, receiverAddress } = getValues()
    const pin = latitude !== null && longitude !== null ? { latitude, longitude } : null
    const newDraft = { ...emptyDraft, pin, address: receiverAddress }
    setDraft(newDraft)
    setIsOpen(true)
    // showModal là cửa sổ có sẵn của trình duyệt: tự khóa phần trang phía sau và đóng được bằng phím Esc.
    dialogRef.current?.showModal()
    return newDraft
  }

  function openAtAddress() {
    const { pin, address } = openDialog()
    // Đã gõ địa chỉ mà chưa có ghim thì tìm chỗ đó trên bản đồ.
    if (!pin && address.trim() !== '') searchAddress(address)
  }

  function openAtCurrentLocation() {
    openDialog()
    // Trình duyệt chỉ cho lấy vị trí trên localhost hoặc trang HTTPS.
    if (!navigator.geolocation) {
      updateDraft({ message: 'Trình duyệt này không lấy được vị trí. Bạn hãy bấm vào bản đồ để ghim.' })
      return
    }

    const task = ++latestTask.current
    updateDraft({ busyText: 'Đang lấy vị trí hiện tại...' })
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        if (task !== latestTask.current) return
        const pin = {
          latitude: Number(coords.latitude.toFixed(6)),
          longitude: Number(coords.longitude.toFixed(6)),
        }
        updateDraft({ focus: pin })
        changePin(pin)
      },
      (error) => {
        if (task !== latestTask.current) return
        updateDraft({
          busyText: '',
          message:
            error.code === error.PERMISSION_DENIED
              ? 'Bạn chưa cho phép lấy vị trí. Bạn vẫn bấm vào bản đồ để ghim được.'
              : 'Không lấy được vị trí hiện tại. Bạn hãy bấm vào bản đồ để ghim.',
        })
      },
      { enableHighAccuracy: true, timeout: 10000 },
    )
  }

  function updateDraft(changes: Partial<MapDraft>) {
    setDraft((current) => ({ ...current, ...changes }))
  }

  // Tìm vị trí của địa chỉ khách đã gõ, giữ nguyên chữ khách gõ.
  async function searchAddress(address: string) {
    const task = ++latestTask.current
    updateDraft({ busyText: 'Đang tìm vị trí trên bản đồ...' })
    // Dịch vụ lỗi thì coi như không tìm được, khách tự ghim.
    const result = await findLocation(address).catch(() => null)
    if (task !== latestTask.current) return

    const pin = result?.location ?? null
    updateDraft({
      pin,
      focus: pin,
      busyText: '',
      message: pin
        ? 'Đã ghim gần địa chỉ này. Bạn hãy xem ghim đã đúng chỗ chưa.'
        : 'Không tìm thấy địa chỉ này trên bản đồ. Bạn hãy bấm vào bản đồ để ghim.',
    })
  }

  // Khách đặt ghim mới: tìm địa chỉ của chỗ đó để xem trước.
  async function changePin(pin: MapLocation) {
    const task = ++latestTask.current
    updateDraft({ pin, address: '', busyText: 'Đang tìm địa chỉ...', message: '' })
    const result = await getAddressAt(pin).catch(() => null)
    if (task !== latestTask.current) return

    updateDraft({
      address: result?.address ?? '',
      busyText: '',
      message: result?.address ? '' : 'Chưa tìm được địa chỉ ở vị trí này. Bạn bấm OK để giữ ghim rồi tự gõ địa chỉ.',
    })
  }

  // Khách bấm OK: lúc này mới đưa ghim và địa chỉ vào form.
  function confirmDraft() {
    if (!draft.pin) return
    const oldAddress = getValues('receiverAddress')
    if (draft.address !== oldAddress) {
      setReplacedAddress(typedAddress.current)
      typedAddress.current = ''
      setValue('receiverAddress', draft.address, { shouldValidate: draft.address !== '' })
    }
    pinnedAddress.current = draft.address
    setValue('latitude', draft.pin.latitude)
    setValue('longitude', draft.pin.longitude)
  }

  // Chạy khi cửa sổ đóng, dù bằng OK, Thoát hay phím Esc.
  function handleClose() {
    latestTask.current++
    setIsOpen(false)
  }

  // Lấy lại chữ khách đã gõ mà không đổi ghim, ví dụ khi bản đồ không biết tên ngõ.
  function restoreTypedAddress() {
    pinnedAddress.current = replacedAddress
    typedAddress.current = replacedAddress
    setValue('receiverAddress', replacedAddress, { shouldValidate: true })
    setReplacedAddress('')
  }

  const addressField = field('receiverAddress', {
    validate: (value) => value.trim() !== '' || 'Vui lòng gõ địa chỉ hoặc lấy vị trí từ bản đồ.',
    maxLength: { value: 500, message: 'Địa chỉ tối đa 500 ký tự.' },
  })

  return (
    <div className="space-y-2">
      <FormField
        label="Địa chỉ nhận hàng"
        autoComplete="street-address"
        error={errors.receiverAddress?.message}
        {...addressField}
        onChange={(event) => {
          addressField.onChange(event)
          handleTyping(event.target.value)
        }}
        onBlur={(event) => {
          addressField.onBlur(event)
          handleBlur()
        }}
      />
      {replacedAddress && (
        <button
          type="button"
          onClick={restoreTypedAddress}
          className="cursor-pointer text-left text-sm text-brand-dark underline"
        >
          Dùng lại địa chỉ đã gõ: {replacedAddress}
        </button>
      )}
      <div className="flex flex-wrap gap-2">
        <button type="button" onClick={openAtCurrentLocation} className={buttonClass}>
          Lấy vị trí hiện tại
        </button>
        <button type="button" onClick={openAtAddress} className={buttonClass}>
          Lấy vị trí từ bản đồ
        </button>
      </div>
      {hasPin && <p className="text-sm text-gray-700">Đã ghim vị trí trên bản đồ.</p>}

      <MapDialog
        ref={dialogRef}
        isOpen={isOpen}
        draft={draft}
        onPinChange={changePin}
        onConfirm={confirmDraft}
        onClose={handleClose}
      />
    </div>
  )
}
