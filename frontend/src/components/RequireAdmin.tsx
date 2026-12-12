import type { ReactNode } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { EmptyState } from './ui'

export function RequireAdmin({ children }: { children: ReactNode }) {
  const { user } = useAuth()
  const location = useLocation()

  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (user.role !== 'Admin') {
    return (
      <div className="container main">
        <EmptyState icon="🔒" title="Доступ лише для адміністратора">
          <Link to="/" className="btn btn-primary">На головну</Link>
        </EmptyState>
      </div>
    )
  }

  return <>{children}</>
}
