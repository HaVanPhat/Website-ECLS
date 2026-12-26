import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { ChangeEvent } from 'react'
import { removeAvatar, updateAvatar } from '../api.ts'
import type { Profile } from '../types.ts'
import Avatar from './Avatar.tsx'

type AvatarFormProps = {
  profile: Profile
}

const maxMegabytes = 5

// Đổi hoặc gỡ ảnh đại diện. Chọn ảnh xong là lưu luôn.
export default function AvatarForm({ profile }: AvatarFormProps) {
  const queryClient = useQueryClient()
  const save = useMutation({
    // null là gỡ ảnh đang có.
    mutationFn: async (file: File | null) => {
      if (!file) return removeAvatar()
      // Báo ngay, không phải chờ gửi hết file lớn rồi mới biết. Backend vẫn kiểm tra lại.
      if (file.size > maxMegabytes * 1024 * 1024) throw new Error(`Ảnh tối đa ${maxMegabytes} MB.`)
      return updateAvatar(file)
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['profile'] }),
  })

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    // Xóa lựa chọn cũ, để chọn lại đúng file vừa bị lỗi thì trình duyệt vẫn báo có thay đổi.
    event.target.value = ''
    if (file) save.mutate(file)
  }

  return (
    <div className="flex flex-wrap items-center gap-4">
      <Avatar avatarUrl={profile.avatarUrl} fullName={profile.fullName} />
      <div>
        <div className="flex flex-wrap gap-3">
          {/* Ô chọn file nằm ẩn trong label, bấm vào chữ là mở được. Vẫn dùng được bằng bàn phím. */}
          <label className="cursor-pointer rounded-md border border-brand px-4 py-2 text-brand-dark focus-within:outline-2 hover:bg-brand-light">
            {save.isPending ? 'Đang lưu...' : profile.avatarUrl ? 'Đổi ảnh' : 'Chọn ảnh'}
            <input
              type="file"
              accept="image/jpeg,image/png,image/webp"
              disabled={save.isPending}
              onChange={handleChange}
              className="sr-only"
            />
          </label>
          {profile.avatarUrl && (
            <button
              type="button"
              disabled={save.isPending}
              onClick={() => save.mutate(null)}
              className="cursor-pointer rounded-md border border-gray-300 px-4 py-2 hover:border-brand disabled:opacity-60"
            >
              Gỡ ảnh
            </button>
          )}
        </div>
        <p className="mt-2 text-sm text-gray-600">Ảnh JPG, PNG hoặc WebP, tối đa {maxMegabytes} MB.</p>
        {save.isError && (
          <p role="alert" className="mt-2 text-red-700">
            {save.error.message}
          </p>
        )}
      </div>
    </div>
  )
}
