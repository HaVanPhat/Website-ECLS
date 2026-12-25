type QuantityInputProps = {
  quantity: number
  max: number
  onChange: (quantity: number) => void
}

// Nút trừ, số lượng, nút cộng. Dùng ở trang chi tiết và trang giỏ hàng.
export default function QuantityInput({ quantity, max, onChange }: QuantityInputProps) {
  const buttonClass = 'cursor-pointer px-3 py-1 text-lg disabled:cursor-default disabled:opacity-40'

  return (
    <div className="inline-flex items-center rounded-md border border-gray-300 bg-white">
      <button
        type="button"
        aria-label="Giảm số lượng"
        disabled={quantity <= 1}
        // Tồn kho có thể vừa giảm xuống dưới số đang chọn, khi đó nhảy thẳng về mức còn lại.
        onClick={() => onChange(Math.max(1, Math.min(quantity - 1, max)))}
        className={buttonClass}
      >
        −
      </button>
      <span aria-live="polite" className="min-w-8 text-center">
        {quantity}
      </span>
      <button
        type="button"
        aria-label="Tăng số lượng"
        disabled={quantity >= max}
        onClick={() => onChange(quantity + 1)}
        className={buttonClass}
      >
        +
      </button>
    </div>
  )
}
