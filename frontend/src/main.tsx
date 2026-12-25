import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router/dom'
import './index.css'
import { router } from './router.tsx'

// Nơi TanStack Query giữ dữ liệu đã tải, để mở lại trang cũ không phải chờ.
const queryClient = new QueryClient({
  defaultOptions: {
    // Lỗi thì chỉ thử lại một lần, để khách không phải chờ lâu mới thấy thông báo.
    queries: { retry: 1 },
  },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
