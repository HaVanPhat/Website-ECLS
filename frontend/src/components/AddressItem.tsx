import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { deleteAddress, setDefaultAddress } from '../api.ts'
import type { Address } from '../types.ts'

type AddressItemProps = {
  address: Address
  onEdit: () => void
}

const buttonClass =
  'cursor-pointer rounded-md border border-gray-300 px-3 py-2 hover:border-brand disabled:cursor-default disabled:opacity-60'

export default function AddressItem({ address, onEdit }: AddressItemProps) {
  const queryClient = useQueryClient()
  // Bấm "Xóa" thì hỏi lại một lần, tránh bấm nhầm.
  const [isConfirming, setIsConfirming] = useState(false)

  // Làm xong hay bị lỗi cũng tải lại sổ, vì sổ có thể vừa được sửa ở cửa sổ khác.
  const reload = () => queryClient.invalidateQueries({ queryKey: ['addresses'] })
  const setDefault = useMutation({ mutationFn: () => setDefaultAddress(address.id), onSettled: reload })
  const remove = useMutation({ mutationFn: () => deleteAddress(address.id), onSettled: reload })

  const isBusy = setDefault.isPending || remove.isPending
  const error = setDefault.error ?? remove.error

  return (
    <li className="rounded-lg bg-white p-4 shadow-sm">
      <p className="font-semibold">
        {address.receiverName}
        {address.isDefault && (
          <span className="ml-2 rounded-full bg-brand-light px-3 py-1 text-sm font-medium text-brand-dark">
            Mặc định
          </span>
        )}
      </p>
      <p>{address.receiverPhone}</p>
      <p className="break-words">{address.receiverAddress}</p>
      {address.addressDetail && <p className="break-words text-gray-600">Ghi chú: {address.addressDetail}</p>}

      {error && (
        <p role="alert" className="mt-2 text-red-700">
          {error.message}
        </p>
      )}

      <div className="mt-3 flex flex-wrap items-center gap-2 text-sm">
        {isConfirming ? (
          <>
            <span>Xóa địa chỉ này?</span>
            <button
              type="button"
              disabled={isBusy}
              onClick={() => remove.mutate()}
              className="cursor-pointer rounded-md bg-red-700 px-3 py-2 text-white hover:bg-red-800 disabled:cursor-default disabled:opacity-60"
            >
              Xác nhận xóa
            </button>
            <button type="button" disabled={isBusy} onClick={() => setIsConfirming(false)} className={buttonClass}>
              Không xóa
            </button>
          </>
        ) : (
          <>
            <button type="button" disabled={isBusy} onClick={onEdit} className={buttonClass}>
              Sửa
            </button>
            <button type="button" disabled={isBusy} onClick={() => setIsConfirming(true)} className={buttonClass}>
              Xóa
            </button>
            {!address.isDefault && (
              <button type="button" disabled={isBusy} onClick={() => setDefault.mutate()} className={buttonClass}>
                Đặt làm mặc định
              </button>
            )}
          </>
        )}
      </div>
    </li>
  )
}
