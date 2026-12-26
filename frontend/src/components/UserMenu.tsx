import { useEffect, useRef, useState } from 'react'
import { NavLink, useLocation, useNavigate } from 'react-router'
import { useAuthStore, useIsStaff } from '../authStore.ts'
import type { User } from '../types.ts'

type UserMenuProps = {
  user: User
}

const itemClass = 'block w-full cursor-pointer px-4 py-3 text-left hover:bg-brand-light'

// Nút tên người dùng trên header, bấm vào thì mở danh sách việc của tài khoản.
export default function UserMenu({ user }: UserMenuProps) {
  const [isOpen, setIsOpen] = useState(false)
  const boxRef = useRef<HTMLDivElement>(null)
  const buttonRef = useRef<HTMLButtonElement>(null)
  const logout = useAuthStore((state) => state.logout)
  const setCustomerView = useAuthStore((state) => state.setCustomerView)
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const isStaff = useIsStaff()
  const isAdmin = user.roles.includes('Admin')

  const links = [
    { to: '/profile', label: 'Trang cá nhân' },
    // Đơn mua và sổ địa chỉ chỉ khách hàng mới có.
    ...(isStaff
      ? []
      : [
          { to: '/orders', label: 'Đơn hàng' },
          { to: '/addresses', label: 'Địa chỉ' },
        ]),
  ]

  // Chỉ khi menu đang mở mới theo dõi: bấm ra ngoài hoặc nhấn Esc thì đóng.
  useEffect(() => {
    if (!isOpen) return
    function handlePointerDown(event: PointerEvent) {
      if (!boxRef.current?.contains(event.target as Node)) setIsOpen(false)
    }
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key !== 'Escape') return
      setIsOpen(false)
      buttonRef.current?.focus()
    }
    document.addEventListener('pointerdown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('pointerdown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [isOpen])

  // Về trang chủ xong mới thoát. Nếu thoát ngay ở trang cần đăng nhập, trang đó sẽ nhớ địa chỉ cũ
  // và đưa người đăng nhập sau vào trang của người trước. flushSync để trang đổi ngay, không chờ.
  async function leave(goToLogin: boolean) {
    await navigate('/', { flushSync: true })
    logout()
    if (goToLogin) navigate('/login')
  }

  // Khách không vào được trang quản trị nên phải về trang chủ trước. Ở trang khác thì xem luôn trang đó.
  async function viewAsCustomer() {
    setIsOpen(false)
    if (pathname.startsWith('/admin')) await navigate('/', { flushSync: true })
    setCustomerView(true)
  }

  return (
    <div
      ref={boxRef}
      className="relative"
      // Dùng phím Tab đi ra khỏi menu thì đóng lại.
      onBlur={(event) => {
        if (event.relatedTarget && !event.currentTarget.contains(event.relatedTarget)) setIsOpen(false)
      }}
    >
      <button
        ref={buttonRef}
        type="button"
        aria-expanded={isOpen}
        onClick={() => setIsOpen(!isOpen)}
        className="flex cursor-pointer items-center gap-2 rounded-md border border-brand px-3 py-2 text-brand-dark hover:bg-brand-light"
      >
        {/* Tên dài được cắt bớt, tên đầy đủ nằm trong menu. */}
        <span className="max-w-32 truncate font-medium">{user.fullName}</span>
        <svg viewBox="0 0 12 8" aria-hidden="true" className={`w-3 ${isOpen ? 'rotate-180' : ''}`}>
          <path d="M1 1.5 6 6.5 11 1.5" fill="none" stroke="currentColor" strokeWidth="2" />
        </svg>
      </button>

      {isOpen && (
        <div className="absolute right-0 z-10 mt-2 w-64 overflow-hidden rounded-md border border-gray-200 bg-white text-base whitespace-normal shadow-lg">
          <div className="border-b border-gray-200 px-4 py-3 wrap-anywhere">
            <p className="font-semibold">{user.fullName}</p>
            <p className="text-sm text-gray-600">{user.email}</p>
          </div>
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              onClick={() => setIsOpen(false)}
              className={({ isActive }) => `${itemClass} ${isActive ? 'bg-brand-light font-semibold text-brand-dark' : ''}`}
            >
              {link.label}
            </NavLink>
          ))}
          <div className="border-t border-gray-200">
            {isStaff && isAdmin && (
              <button type="button" onClick={viewAsCustomer} className={itemClass}>
                Xem như khách hàng
              </button>
            )}
            {isStaff && !isAdmin && (
              <button type="button" onClick={() => leave(true)} className={itemClass}>
                Đổi tài khoản
              </button>
            )}
            <button type="button" onClick={() => leave(false)} className={itemClass}>
              Đăng xuất
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
