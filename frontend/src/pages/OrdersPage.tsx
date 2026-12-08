import { useState } from 'react'
import { Link } from 'react-router-dom'
import { ordersApi } from '../api/endpoints'
import type { OrderStatus, OrderSummary } from '../api/types'
import { EmptyState, ErrorState, Pagination, Spinner, StatusBadge } from '../components/ui'
import { deliveryLabels, formatDateTime, formatMoney, plural, shortId, statusLabels } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useOrderUpdates } from '../notifications/NotificationsContext'

const filters: (OrderStatus | undefined)[] = [undefined, 'Created', 'Accepted', 'Preparing', 'Delivering', 'Delivered', 'Cancelled']

export function OrderRow({ order }: { order: OrderSummary }) {
  return (
    <Link to={`/orders/${order.id}`} className="order-row">
      <div>
        <strong>{order.restaurantName}</strong>
        <span className="muted small">№{shortId(order.id)} · {formatDateTime(order.createdAt)} · {order.itemsCount} {plural(order.itemsCount, 'позиція', 'позиції', 'позицій')} · {deliveryLabels[order.deliveryType]}</span>
      </div>
      <StatusBadge status={order.status} />
      <strong className="order-total">{formatMoney(order.total)}</strong>
    </Link>
  )
}

export function OrdersPage() {
  const [status, setStatus] = useState<OrderStatus | undefined>(undefined)
  const [page, setPage] = useState(1)
  const orders = useAsync(() => ordersApi.list(status, page), [status, page])

  useOrderUpdates(update => {
    orders.setData(current => current && {
      ...current,
      items: current.items.map(o => (o.id === update.orderId ? { ...o, status: update.status } : o))
    })
  })

  return (
    <div>
      <h1>Мої замовлення</h1>
      <div className="chips">
        {filters.map(f => (
          <button key={f ?? 'all'} className={`chip ${status === f ? 'active' : ''}`} onClick={() => { setStatus(f); setPage(1) }}>
            {f ? statusLabels[f] : 'Усі'}
          </button>
        ))}
      </div>
      {orders.error ? <ErrorState message={orders.error.message} onRetry={orders.reload} />
        : !orders.data ? <Spinner />
        : orders.data.items.length === 0 ? (
          <EmptyState icon="🧾" title={status ? 'Немає замовлень з таким статусом' : 'Ви ще нічого не замовляли'}>
            <Link to="/" className="btn btn-primary">Обрати заклад</Link>
          </EmptyState>
        ) : (
          <div className="card list-card">
            {orders.data.items.map(o => <OrderRow key={o.id} order={o} />)}
            <Pagination page={orders.data.page} totalPages={orders.data.totalPages} onChange={setPage} />
          </div>
        )}
    </div>
  )
}
