import type { ComponentProps } from 'react'
import { documentTypes, maxDocumentMegabytes } from '../../workTaskFiles.ts'
import FormField from '../FormField.tsx'

// Ô chọn file tài liệu, dùng cho file giao việc và file báo cáo.
export default function DocumentField(props: ComponentProps<typeof FormField>) {
  return (
    <div>
      <FormField {...props} type="file" accept={documentTypes} />
      <p className="mt-1 text-sm text-gray-600">
        PDF, Word (.docx) hoặc Excel (.xlsx), tối đa {maxDocumentMegabytes} MB.
      </p>
    </div>
  )
}
