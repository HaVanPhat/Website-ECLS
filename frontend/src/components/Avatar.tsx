type AvatarProps = {
  avatarUrl: string | null
  fullName: string
}

// Ảnh đại diện hình tròn. Chưa có ảnh thì hiện chữ cái đầu của tên.
export default function Avatar({ avatarUrl, fullName }: AvatarProps) {
  if (avatarUrl) {
    return <img src={avatarUrl} alt={`Ảnh đại diện của ${fullName}`} className="size-24 shrink-0 rounded-full object-cover" />
  }

  // Tên tiếng Việt đứng cuối, ví dụ "Nguyễn Văn An" thì lấy chữ A.
  const firstName = fullName.trim().split(/\s+/).at(-1) ?? ''
  return (
    <div
      aria-hidden="true"
      className="flex size-24 shrink-0 items-center justify-center rounded-full bg-brand-light text-4xl font-semibold text-brand-dark"
    >
      {firstName.charAt(0).toUpperCase()}
    </div>
  )
}
