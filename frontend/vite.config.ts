import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // Google yêu cầu header này khi thử nút đăng nhập trên http://localhost.
    headers: { 'Referrer-Policy': 'no-referrer-when-downgrade' },
    proxy: {
      // Chuyển mọi địa chỉ /api sang backend, nhờ vậy trình duyệt coi web và API
      // là cùng một nơi và không chặn.
      '/api': 'http://localhost:5067',
      // Ảnh sản phẩm cũng do backend giữ.
      '/uploads': 'http://localhost:5067',
    },
  },
})
