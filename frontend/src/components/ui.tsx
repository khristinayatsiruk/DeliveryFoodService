import { useEffect, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import type { OrderStatus } from '../api/types'
import { cuisineEmoji, statusLabels } from '../lib/format'

export function Spinner({ label = 'Завантаження…' }: { label?: string }) {
  return (
    <div className="spinner-wrap" role="status">
      <span className="spinner" />
      <span>{label}</span>
    </div>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="empty">
      <div className="empty-icon">⚠️</div>
      <p>{message}</p>
      {onRetry && <button className="btn" onClick={onRetry}>Спробувати ще раз</button>}
    </div>
  )
}

export function EmptyState({ icon, title, children }: { icon: string; title: string; children?: ReactNode }) {
  return (
    <div className="empty">
      <div className="empty-icon">{icon}</div>
      <h3>{title}</h3>
      {children}
    </div>
  )
}

export function Stars({ value, size = 'sm' }: { value: number; size?: 'sm' | 'lg' }) {
  const rounded = Math.round(value)
  return (
    <span className={`stars stars-${size}`} aria-label={`Рейтинг ${value.toFixed(1)} з 5`}>
      {[1, 2, 3, 4, 5].map(i => <span key={i} className={i <= rounded ? 'on' : ''}>★</span>)}
    </span>
  )
}

export function StatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`badge status-${status.toLowerCase()}`}>{statusLabels[status]}</span>
}

const palettes: Record<string, [string, string]> = {
  Ukrainian: ['#f59f00', '#e8590c'],
  Italian: ['#e03131', '#f76707'],
  Japanese: ['#c2255c', '#5f3dc4'],
  Georgian: ['#a61e4d', '#e8590c'],
  American: ['#1971c2', '#e03131'],
  Asian: ['#2b8a3e', '#f08c00'],
  Other: ['#495057', '#868e96']
}

export function Cover({ cuisine, name, imageUrl, className = '' }: { cuisine: string; name: string; imageUrl?: string | null; className?: string }) {
  if (imageUrl) return <img className={`cover ${className}`} src={imageUrl} alt={name} loading="lazy" />
  const [a, b] = palettes[cuisine] ?? palettes.Other
  return (
    <div className={`cover cover-placeholder ${className}`} style={{ background: `linear-gradient(135deg, ${a}, ${b})` }} aria-hidden>
      <span>{cuisineEmoji[cuisine] ?? '🍽️'}</span>
    </div>
  )
}

export function Modal({ title, onClose, children, footer }: { title: string; onClose: () => void; children: ReactNode; footer?: ReactNode }) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onMouseDown={onClose}>
      <div className="modal" role="dialog" aria-modal="true" aria-label={title} onMouseDown={e => e.stopPropagation()}>
        <div className="modal-head">
          <h3>{title}</h3>
          <button className="icon-btn" onClick={onClose} aria-label="Закрити">✕</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

export function Pagination({ page, totalPages, onChange }: { page: number; totalPages: number; onChange: (page: number) => void }) {
  if (totalPages <= 1) return null
  return (
    <div className="pagination">
      <button className="btn btn-ghost" disabled={page <= 1} onClick={() => onChange(page - 1)}>← Назад</button>
      <span>{page} / {totalPages}</span>
      <button className="btn btn-ghost" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>Далі →</button>
    </div>
  )
}

export function QuantityStepper({ value, onChange, disabled, max = 50 }: { value: number; onChange: (v: number) => void; disabled?: boolean; max?: number }) {
  return (
    <div className="stepper">
      <button onClick={() => onChange(value - 1)} disabled={disabled} aria-label="Менше">−</button>
      <span>{value}</span>
      <button onClick={() => onChange(value + 1)} disabled={disabled || value >= max} aria-label="Більше">+</button>
    </div>
  )
}

export function BackLink({ to, children }: { to: string; children: ReactNode }) {
  return <Link className="back-link" to={to}>← {children}</Link>
}
