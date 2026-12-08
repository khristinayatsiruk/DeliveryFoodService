import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { notificationsApi } from '../api/endpoints'
import type { Notification } from '../api/types'
import { useToast } from '../components/Toasts'
import { EmptyState, ErrorState, Pagination, Spinner } from '../components/ui'
import { errorMessage } from '../lib/errors'
import { formatDateTime } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useNotifications } from '../notifications/NotificationsContext'

const icons: Record<Notification['type'], string> = { OrderStatus: '🛵', Bonus: '🎁', Promotion: '📣' }

export function NotificationsPage() {
  const toast = useToast()
  const { latest, unread, setUnread, refreshUnread } = useNotifications()
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [page, setPage] = useState(1)
  const list = useAsync(() => notificationsApi.list(unreadOnly, page), [unreadOnly, page])

  useEffect(() => {
    if (latest.length && page === 1) void list.reload()
  }, [latest.length])

  const markRead = async (n: Notification) => {
    if (n.isRead) return
    list.setData(d => d && { ...d, items: d.items.map(x => (x.id === n.id ? { ...x, isRead: true } : x)) })
    setUnread(Math.max(0, unread - 1))
    try {
      await notificationsApi.markRead(n.id)
    } catch (e) {
      toast.error(errorMessage(e))
      void refreshUnread()
    }
  }

  const markAll = async () => {
    try {
      await notificationsApi.markAllRead()
      setUnread(0)
      await list.reload()
    } catch (e) {
      toast.error(errorMessage(e))
    }
  }

  return (
    <div className="notifications-page">
      <div className="section-head">
        <h1>Сповіщення</h1>
        <button className="btn btn-ghost" disabled={unread === 0} onClick={() => void markAll()}>Позначити всі прочитаними</button>
      </div>
      <div className="chips">
        <button className={`chip ${!unreadOnly ? 'active' : ''}`} onClick={() => { setUnreadOnly(false); setPage(1) }}>Усі</button>
        <button className={`chip ${unreadOnly ? 'active' : ''}`} onClick={() => { setUnreadOnly(true); setPage(1) }}>Непрочитані {unread > 0 && `(${unread})`}</button>
      </div>
      {list.error ? <ErrorState message={list.error.message} onRetry={list.reload} />
        : !list.data ? <Spinner />
        : list.data.items.length === 0 ? <EmptyState icon="🔔" title={unreadOnly ? 'Усе прочитано' : 'Сповіщень ще немає'} />
        : (
          <div className="card list-card">
            {list.data.items.map(n => (
              <div key={n.id} className={`notification ${n.isRead ? '' : 'unread'}`} onClick={() => void markRead(n)}>
                <span className="notification-icon">{icons[n.type]}</span>
                <div>
                  <p>{n.message}</p>
                  <span className="muted small">
                    {formatDateTime(n.createdAt)}
                    {n.orderId && <> · <Link to={`/orders/${n.orderId}`} onClick={e => e.stopPropagation()}>до замовлення</Link></>}
                  </span>
                </div>
                {!n.isRead && <span className="unread-dot" aria-label="непрочитане" />}
              </div>
            ))}
            <Pagination page={list.data.page} totalPages={list.data.totalPages} onChange={setPage} />
          </div>
        )}
    </div>
  )
}
