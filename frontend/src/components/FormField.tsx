import type { ComponentProps } from 'react'

// Nhận mọi thuộc tính của thẻ input, thêm nhãn và câu báo lỗi.
type FormFieldProps = ComponentProps<'input'> & {
  name: string
  label: string
  error?: string
}

export default function FormField({ label, error, ...inputProps }: FormFieldProps) {
  const errorId = `${inputProps.name}-error`

  return (
    <div>
      <label htmlFor={inputProps.name} className="mb-1 block font-medium">
        {label}
      </label>
      {/* Hai thuộc tính aria giúp trình đọc màn hình đọc được câu báo lỗi của ô này. */}
      <input
        {...inputProps}
        id={inputProps.name}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? errorId : undefined}
        className={`w-full rounded-md border px-3 py-2 ${error ? 'border-red-700' : 'border-gray-300'}`}
      />
      {error && (
        <p id={errorId} className="mt-1 text-sm text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}
