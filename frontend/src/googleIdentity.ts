// Phần nối với thư viện "Sign in with Google" của Google.
// Google yêu cầu tải thẳng từ máy chủ của họ, nên không cài qua npm.
const SCRIPT_URL = 'https://accounts.google.com/gsi/client'

// Chỉ khai báo kiểu cho những hàm web này dùng.
type GoogleIdentity = {
  initialize: (options: { client_id: string; callback: (response: { credential: string }) => void }) => void
  renderButton: (parent: HTMLElement, options: Record<string, string | number>) => void
}

declare global {
  interface Window {
    google?: { accounts: { id: GoogleIdentity } }
  }
}

let loading: Promise<GoogleIdentity> | null = null

// Tải một lần rồi dùng lại, dù khách mở lại trang đăng nhập nhiều lần.
export function loadGoogleIdentity(): Promise<GoogleIdentity> {
  loading ??= new Promise<GoogleIdentity>((resolve, reject) => {
    const fail = () => {
      // Xóa kết quả lỗi, để lần mở trang sau được thử tải lại.
      loading = null
      reject(new Error('Không tải được nút đăng nhập Google. Bạn vẫn đăng nhập được bằng email và mật khẩu.'))
    }
    const script = document.createElement('script')
    script.src = SCRIPT_URL
    script.onload = () => (window.google ? resolve(window.google.accounts.id) : fail())
    script.onerror = fail
    document.head.append(script)
  })
  return loading
}
