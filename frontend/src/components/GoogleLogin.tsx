import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { ApiError, getGoogleSettings, loginWithGoogle } from '../api.ts'
import { useAuthStore } from '../authStore.ts'
import { loadGoogleIdentity } from '../googleIdentity.ts'
import GoogleLinkForm from './GoogleLinkForm.tsx'

// Nút "Tiếp tục với Google" ở trang đăng nhập. Chưa có tài khoản thì backend tự tạo.
export default function GoogleLogin() {
  const saveSession = useAuthStore((state) => state.login)
  const buttonRef = useRef<HTMLDivElement>(null)
  const [error, setError] = useState('')
  // Giữ lại token khi email đã có tài khoản, để gửi lại kèm mật khẩu.
  const [tokenToLink, setTokenToLink] = useState('')

  const { data: settings } = useQuery({
    queryKey: ['google-settings'],
    queryFn: getGoogleSettings,
    staleTime: Infinity,
  })
  const clientId = settings?.clientId

  useEffect(() => {
    if (!clientId || tokenToLink) return
    // Rời trang trong lúc đang tải thì bỏ qua kết quả.
    let isActive = true

    // Google gọi hàm này sau khi người dùng chọn xong tài khoản.
    async function handleCredential({ credential }: { credential: string }) {
      setError('')
      try {
        saveSession(await loginWithGoogle(credential))
      } catch (error) {
        // 409 là email đã có tài khoản, phải nhập mật khẩu để liên kết.
        if (error instanceof ApiError && error.status === 409) setTokenToLink(credential)
        else setError((error as Error).message)
      }
    }

    loadGoogleIdentity()
      .then((google) => {
        const container = buttonRef.current
        if (!isActive || !container) return
        google.initialize({ client_id: clientId, callback: handleCredential })
        // Google tự vẽ nút trong khung này. Độ rộng tính bằng pixel, tối đa 400.
        google.renderButton(container, {
          text: 'continue_with',
          locale: 'vi',
          width: Math.min(container.offsetWidth, 400),
        })
      })
      .catch((error: Error) => {
        if (isActive) setError(error.message)
      })

    return () => {
      isActive = false
    }
  }, [clientId, tokenToLink, saveSession])

  // Backend chưa cài Client ID thì ẩn hẳn, trang vẫn dùng được bằng email và mật khẩu.
  if (!clientId) return null

  return (
    <div className="mt-6 border-t border-gray-200 pt-6">
      {tokenToLink ? (
        <GoogleLinkForm idToken={tokenToLink} onCancel={() => setTokenToLink('')} />
      ) : (
        // Giữ sẵn chiều cao của nút, để trang không bị giật khi nút hiện ra.
        <div ref={buttonRef} className="flex min-h-11 justify-center" />
      )}
      {error && (
        <p role="alert" className="mt-3 text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}
