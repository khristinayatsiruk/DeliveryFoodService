import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { useNotifications } from '../notifications/NotificationsContext'
import { cardLabels, formatMoney } from '../lib/format'
import { Modal } from './ui'

function UserMenu() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  const location = useLocation()

  useEffect(() => {
    setOpen(false)
  }, [location.pathname])

  useEffect(() => {
    const onClick = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('mousedown', onClick)
    return () => document.removeEventListener('mousedown', onClick)
  }, [])

  if (!user) return null
  const initials = user.fullName.split(' ').map(p => p[0]).slice(0, 2).join('').toUpperCase()

  return (
    <div className="user-menu" ref={ref}>
      <button className="avatar" onClick={() => setOpen(o => !o)} aria-expanded={open} aria-label="Меню користувача">{initials}</button>
      {open && (
        <div className="dropdown">
          <div className="dropdown-head">
            <strong>{user.fullName}</strong>
            <span className="muted small">{user.email}</span>
            {user.role === 'Customer' && <span className={`card-chip card-${user.loyaltyCard.toLowerCase()}`}>{cardLabels[user.loyaltyCard] ?? user.loyaltyCard}</span>}
          </div>
          {user.role === 'Customer' && (
            <>
              <Link to="/cabinet">Особистий кабінет</Link>
              <Link to="/orders">Мої замовлення</Link>
              <Link to="/cabinet/favorites">Улюблені заклади</Link>
              <Link to="/cabinet/loyalty">Бонуси та картка</Link>
            </>
          )}
          {user.role === 'Admin' && <Link to="/admin">Адмін-панель</Link>}
          <button onClick={() => { logout(); navigate('/') }}>Вийти</button>
        </div>
      )}
    </div>
  )
}

function CartReplaceDialog() {
  const { pendingReplace, confirmReplace, cancelReplace, cart } = useCart()
  if (!pendingReplace) return null
  return (
    <Modal
      title="Почати новий кошик?"
      onClose={cancelReplace}
      footer={
        <>
          <button className="btn btn-ghost" onClick={cancelReplace}>Залишити як є</button>
          <button className="btn btn-primary" onClick={() => void confirmReplace()}>Очистити й додати</button>
        </>
      }
    >
      <p>
        У кошику вже є страви з «{cart?.restaurantName}». Замовлення оформлюється з одного закладу,
        тож щоб додати «{pendingReplace.dishName}», поточний кошик буде очищено.
      </p>
    </Modal>
  )
}

export function Layout() {
  const { user, isCustomer } = useAuth()
  const { cart } = useCart()
  const { unread, live } = useNotifications()
  const location = useLocation()

  useEffect(() => {
    window.scrollTo(0, 0)
  }, [location.pathname])

  return (
    <div className="app">
      <header className="header">
        <div className="container header-inner">
          <Link to="/" className="logo">
            <span className="logo-mark">🍲</span>
            <span>Смакота</span>
          </Link>
          <nav className="nav">
            <NavLink to="/" end>Заклади</NavLink>
            {isCustomer && <NavLink to="/orders">Замовлення</NavLink>}
            {isCustomer && <NavLink to="/cabinet">Кабінет</NavLink>}
            {user?.role === 'Admin' && <NavLink to="/admin">Адмін-панель</NavLink>}
          </nav>
          <div className="header-actions">
            {isCustomer && (
              <>
                <Link to="/notifications" className="icon-link" aria-label={`Сповіщення: ${unread} непрочитаних`} title={live ? 'Сповіщення в реальному часі' : 'Підключення…'}>
                  <span>🔔</span>
                  {unread > 0 && <span className="counter">{unread > 99 ? '99+' : unread}</span>}
                  <span className={`live-dot ${live ? 'on' : ''}`} />
                </Link>
                <Link to="/cart" className="cart-btn">
                  <span>🛒</span>
                  {cart && cart.totalQuantity > 0
                    ? <span>{cart.totalQuantity} · {formatMoney(cart.subtotal)}</span>
                    : <span>Кошик</span>}
                </Link>
              </>
            )}
            {user ? <UserMenu /> : (
              <>
                <Link to="/login" className="btn btn-ghost">Увійти</Link>
                <Link to="/register" className="btn btn-primary">Реєстрація</Link>
              </>
            )}
          </div>
        </div>
      </header>
      <main className="container main">
        <Outlet />
      </main>
      <footer className="footer">
        <div className="container">Смакота · навчальний проєкт сервісу доставки їжі · Львів</div>
      </footer>
      <CartReplaceDialog />
    </div>
  )
}
