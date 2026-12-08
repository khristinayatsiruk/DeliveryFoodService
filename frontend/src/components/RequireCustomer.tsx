import type { ReactNode } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { EmptyState } from './ui'

export function RequireCustomer({ children }: { children: ReactNode }) {
  const { user } = useAuth()
  const location = useLocation()

  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />

  if (user.role !== 'Customer') {
    return (
      <EmptyState icon="🔒" title="Цей розділ для клієнтів">
        <p>Ви увійшли як {user.role === 'Admin' ? 'адміністратор' : 'кур’єр'}. Каталог доступний усім, а замовлення — лише клієнтам.</p>
        <Link className="btn" to="/">До каталогу</Link>
      </EmptyState>
    )
  }

  return <>{children}</>
}
