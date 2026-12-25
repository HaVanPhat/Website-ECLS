type ProductImageProps = {
  imageUrl: string | null
  name: string
}

export default function ProductImage({ imageUrl, name }: ProductImageProps) {
  if (!imageUrl) {
    return (
      <div className="flex aspect-4/3 items-center justify-center rounded-md bg-gray-100 text-gray-500">
        Chưa có ảnh
      </div>
    )
  }

  return <img src={imageUrl} alt={name} className="aspect-4/3 w-full rounded-md object-cover" />
}
