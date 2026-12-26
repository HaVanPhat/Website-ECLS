// Nhớ tài khoản trên máy này. Web chỉ giữ email.
// Mật khẩu do trình duyệt giữ, vì để trong localStorage thì mã độc trên trang đọc được.
const storageKey = 'rememberedEmail'

export function getRememberedEmail() {
  return localStorage.getItem(storageKey) ?? ''
}

export function rememberEmail(email: string) {
  localStorage.setItem(storageKey, email)
}

export function forgetEmail() {
  localStorage.removeItem(storageKey)
}

// TypeScript chưa có sẵn kiểu này, vì mới có Chrome, Edge và các trình duyệt cùng nhân hỗ trợ.
declare global {
  interface Window {
    PasswordCredential?: new (data: { id: string; password: string }) => Credential
  }
}

// Nhờ trình duyệt hiện hộp hỏi lưu mật khẩu. Trình duyệt quyết định có hiện hay không, web không ép được:
// ví dụ khi người dùng đã tắt mục lưu mật khẩu, hoặc mật khẩu này đã lưu rồi.
// Firefox và Safari không có hàm này nhưng thường tự hỏi sau khi đăng nhập.
export function askBrowserToSavePassword(email: string, password: string) {
  if (!window.PasswordCredential) return
  // Không lưu được thì bỏ qua, vì việc đăng nhập đã xong.
  navigator.credentials.store(new window.PasswordCredential({ id: email, password })).catch(() => {})
}
