import { useEffect } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../../auth/AuthContext'
import { useNotifications } from '../../notifications/NotificationsContext'

const links = [
  { to: '/admin', label: 'Дашборд', icon: '📊', end: true },
  { to: '/admin/orders', label: 'Замовлення', icon: '🧾' },
  { to: '/admin/couriers', label: 'Кур’єри', icon: '🛵' },
  { to: '/admin/restaurants', label: 'Заклади й меню', icon: '🍽️' },
  { to: '/admin/users', label: 'Клієнти', icon: '👥' },
  { to: '/admin/reports', label: 'Звіти', icon: '📈' },
  { to: '/admin/settings', label: 'Тарифи й розсилки', icon: '⚙️' }
]

export function AdminLayout() {
  const { user, logout } = useAuth()
  const { live } = useNotifications()
  const navigate = useNavigate()
  const location = useLocation()

  useEffect(() => {
    window.scrollTo(0, 0)
  }, [location.pathname])

  return (
    <div className="admin">
      <aside className="admin-sidebar">
        <Link to="/admin" className="logo">
          <span className="logo-mark">🍲</span>
          <span>Смакота <small>admin</small></span>
        </Link>
        <nav>
          {links.map(l => (
            <NavLink key={l.to} to={l.to} end={l.end}>
              <span>{l.icon}</span>
              {l.label}
            </NavLink>
          ))}
        </nav>
        <div className="admin-sidebar-foot">
          <span className={`live-indicator ${live ? 'on' : ''}`}>{live ? '● наживо' : '○ офлайн'}</span>
          <strong>{user?.fullName}</strong>
          <span className="muted small">{user?.email}</span>
          <div className="row-actions">
            <Link to="/" className="btn btn-ghost btn-sm">На сайт</Link>
            <button className="btn btn-ghost btn-sm" onClick={() => { logout(); navigate('/') }}>Вийти</button>
          </div>
        </div>
      </aside>
      <main className="admin-main">
        <Outlet />
      </main>
    </div>
  )
}
