import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router/dom'
import { isServerUnreachable } from './api.ts'
import './index.css'
import { router } from './router.tsx'

// Nơi TanStack Query giữ dữ liệu đã tải, để mở lại trang cũ không phải chờ.
const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // Lỗi thì chỉ thử lại một lần, để khách không phải chờ lâu mới thấy thông báo.
      // Mất kết nối thì báo ngay, vì đã có refetchInterval bên dưới lo việc thử lại.
      retry: (failureCount, error) => !isServerUnreachable(error) && failureCount < 1,
      // Mở web trước khi API chạy xong thì cứ 3 giây tự tải lại, có dữ liệu thì dừng.
      refetchInterval: (query) => (isServerUnreachable(query.state.error) ? 3000 : false),
    },
  },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
