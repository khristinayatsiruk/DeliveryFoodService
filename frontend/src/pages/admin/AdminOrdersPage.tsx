import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { adminApi } from '../../api/adminEndpoints'
import type { OrderAction } from '../../api/adminTypes'
import type { OrderDetails, OrderStatus } from '../../api/types'
import { OrderTrackingCard } from '../../components/OrderTrackingCard'
import { useToast } from '../../components/Toasts'
import { EmptyState, ErrorState, Modal, Pagination, Spinner, StatusBadge } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { deliveryLabels, formatDateTime, formatMoney, formatTime, paymentLabels, paymentStatusLabels, shortId, statusLabels } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'
import { vehicleEmoji, vehicleLabels } from './adminFormat'

const statuses: (OrderStatus | undefined)[] = [undefined, 'Created', 'Accepted', 'Preparing', 'Delivering', 'Delivered', 'Cancelled']

function DispatchDialog({ order, onClose, onDone }: { order: OrderDetails; onClose: () => void; onDone: (o: OrderDetails) => void }) {
  const toast = useToast()
  const couriers = useAsync(() => adminApi.couriers(), [])
  const [courierId, setCourierId] = useState<string>('')
  const [busy, setBusy] = useState(false)
  const free = (couriers.data ?? []).filter(c => c.isAvailable && !c.activeOrderId)

  const submit = async () => {
    setBusy(true)
    try {
      const updated = await adminApi.dispatch(order.id, courierId || null)
      toast.success('Замовлення передано кур’єру.')
      onDone(updated)
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Передати кур’єру №${shortId(order.id)}`}
      onClose={onClose}
      footer={
        <>
          <button className="btn btn-ghost" onClick={onClose}>Скасувати</button>
          <button className="btn btn-primary" disabled={busy || (couriers.data !== undefined && free.length === 0)} onClick={() => void submit()}>Відправити</button>
        </>
      }
    >
      {!couriers.data ? <Spinner /> : free.length === 0 ? (
        <div className="alert alert-warn">Зараз немає вільних кур’єрів.</div>
      ) : (
        <div className="option-list">
          <label className={`option ${courierId === '' ? 'active' : ''}`}>
            <input type="radio" checked={courierId === ''} onChange={() => setCourierId('')} />
            <strong>⚡ Автоматично</strong>
            <span className="muted small">найближчий вільний кур’єр до закладу</span>
          </label>
          {free.map(c => (
            <label key={c.id} className={`option ${courierId === c.id ? 'active' : ''}`}>
              <input type="radio" checked={courierId === c.id} onChange={() => setCourierId(c.id)} />
              <strong>{vehicleEmoji[c.vehicle]} {c.fullName}</strong>
              <span className="muted small">{vehicleLabels[c.vehicle]} · {c.deliveredOrders} доставок</span>
            </label>
          ))}
        </div>
      )}
    </Modal>
  )
}

function OrderPanel({ id, onClose, onChanged }: { id: string; onClose: () => void; onChanged: () => void }) {
  const toast = useToast()
  const { data: order, error, setData, reload } = useAsync(() => adminApi.order(id), [id])
  const [busy, setBusy] = useState(false)
  const [dispatching, setDispatching] = useState(false)
  const [confirmCancel, setConfirmCancel] = useState(false)

  useEffect(() => {
    if (order?.status !== 'Delivering') return
    const timer = window.setInterval(() => void reload(), 5000)
    return () => window.clearInterval(timer)
  }, [order?.status, reload])

  const act = async (action: OrderAction) => {
    setBusy(true)
    try {
      setData(await adminApi.changeStatus(id, action))
      onChanged()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
      setConfirmCancel(false)
    }
  }

  return (
    <div className="drawer-backdrop" onMouseDown={onClose}>
      <aside className="drawer" onMouseDown={e => e.stopPropagation()}>
        {error ? <ErrorState message={error.message} /> : !order ? <Spinner /> : (
          <>
            <div className="drawer-head">
              <div>
                <h2>№{shortId(order.id)}</h2>
                <p className="muted small">{formatDateTime(order.createdAt)} · {order.restaurantName}</p>
              </div>
              <StatusBadge status={order.status} />
              <button className="icon-btn" onClick={onClose} aria-label="Закрити">✕</button>
            </div>

            <div className="drawer-actions">
              {order.status === 'Created' && <button className="btn btn-primary" disabled={busy} onClick={() => void act('Accept')}>Прийняти</button>}
              {order.status === 'Accepted' && <button className="btn btn-primary" disabled={busy} onClick={() => void act('StartPreparing')}>Почати готувати</button>}
              {order.status === 'Preparing' && order.deliveryType !== 'Pickup' && <button className="btn btn-primary" disabled={busy} onClick={() => setDispatching(true)}>🛵 Передати кур’єру</button>}
              {order.status === 'Preparing' && order.deliveryType === 'Pickup' && <button className="btn btn-primary" disabled={busy} onClick={() => void act('MarkDelivered')}>Видати клієнту</button>}
              {order.status === 'Delivering' && <button className="btn" disabled={busy} onClick={() => void act('MarkDelivered')}>Позначити доставленим</button>}
              {order.canBeCancelled && <button className="btn btn-danger" disabled={busy} onClick={() => setConfirmCancel(true)}>Скасувати</button>}
            </div>

            {order.deliveryType !== 'Pickup' && order.courierId && (
              <OrderTrackingCard orderId={order.id} loader={adminApi.tracking} key={`${order.id}-${order.status}`} />
            )}

            <section className="card">
              <dl className="details two-col">
                <div><dt>Клієнт</dt><dd>{order.customerName}</dd></div>
                <div><dt>Отримання</dt><dd>{deliveryLabels[order.deliveryType]}</dd></div>
                {order.deliveryAddress && <div><dt>Адреса</dt><dd>{order.deliveryAddress}</dd></div>}
                <div><dt>Оплата</dt><dd>{paymentLabels[order.paymentType]}{order.paymentStatus && ` · ${paymentStatusLabels[order.paymentStatus] ?? order.paymentStatus}`}</dd></div>
                {order.estimatedDeliveryAt && <div><dt>Очікуваний час</dt><dd>{formatTime(order.estimatedDeliveryAt)}</dd></div>}
                {order.comment && <div><dt>Коментар</dt><dd>{order.comment}</dd></div>}
              </dl>
            </section>

            <section className="card">
              <h3>Склад</h3>
              <ul className="order-items">
                {order.items.map(i => <li key={i.dishId}><span>{i.quantity} × {i.dishName}</span><span>{formatMoney(i.total)}</span></li>)}
              </ul>
              <dl className="price-lines">
                <div><dt>Страви</dt><dd>{formatMoney(order.subtotal)}</dd></div>
                <div><dt>Доставка</dt><dd>{formatMoney(order.deliveryFee)}</dd></div>
                {order.discount > 0 && <div className="discount"><dt>Знижка</dt><dd>−{formatMoney(order.discount)}</dd></div>}
                {order.bonusUsed > 0 && <div className="discount"><dt>Бонуси</dt><dd>−{formatMoney(order.bonusUsed)}</dd></div>}
              </dl>
              <div className="total-line"><span>Разом</span><strong>{formatMoney(order.total)}</strong></div>
            </section>

            <section className="card">
              <h3>Історія</h3>
              <ul className="history">
                {order.history.map(h => <li key={h.status + h.changedAt}><span>{statusLabels[h.status]}</span><span className="muted">{formatDateTime(h.changedAt)}</span></li>)}
              </ul>
            </section>

            {dispatching && <DispatchDialog order={order} onClose={() => setDispatching(false)} onDone={o => { setData(o); setDispatching(false); onChanged() }} />}
            {confirmCancel && (
              <Modal title="Скасувати замовлення?" onClose={() => setConfirmCancel(false)} footer={
                <>
                  <button className="btn btn-ghost" onClick={() => setConfirmCancel(false)}>Ні</button>
                  <button className="btn btn-danger" onClick={() => void act('Cancel')}>Так, скасувати</button>
                </>
              }>
                <p>Клієнт отримає сповіщення. {order.paymentType === 'Online' ? 'Онлайн-оплату буде повернено.' : ''} {order.bonusUsed > 0 ? 'Списані бонуси повернуться клієнту.' : ''}</p>
              </Modal>
            )}
          </>
        )}
      </aside>
    </div>
  )
}

export function AdminOrdersPage() {
  const [params, setParams] = useSearchParams()
  const status = (params.get('status') as OrderStatus | null) ?? undefined
  const page = Number(params.get('page') ?? 1)
  const selected = params.get('id')
  const orders = useAsync(() => adminApi.orders({ status, page, pageSize: 20 }), [status, page])

  useEffect(() => {
    const timer = window.setInterval(() => void orders.reload(), 10000)
    return () => window.clearInterval(timer)
  }, [orders.reload])

  const set = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params)
    Object.entries(changes).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    setParams(next, { replace: true })
  }

  return (
    <div className="admin-page">
      <div className="admin-head">
        <h1>Замовлення</h1>
        <button className="btn btn-ghost" onClick={() => void orders.reload()}>↻ Оновити</button>
      </div>
      <div className="chips">
        {statuses.map(s => (
          <button key={s ?? 'all'} className={`chip ${status === s ? 'active' : ''}`} onClick={() => set({ status: s ?? null, page: null })}>
            {s ? statusLabels[s] : 'Усі'}
          </button>
        ))}
      </div>
      {orders.error ? <ErrorState message={orders.error.message} onRetry={orders.reload} />
        : !orders.data ? <Spinner />
        : orders.data.items.length === 0 ? <EmptyState icon="🧾" title="Замовлень немає" />
        : (
          <div className="card table-card">
            <table className="table clickable">
              <thead>
                <tr><th>№</th><th>Час</th><th>Клієнт</th><th>Заклад</th><th>Отримання</th><th>Кур’єр</th><th className="num">Сума</th><th>Статус</th></tr>
              </thead>
              <tbody>
                {orders.data.items.map(o => (
                  <tr key={o.id} className={selected === o.id ? 'selected' : ''} onClick={() => set({ id: o.id })}>
                    <td className="mono">{shortId(o.id)}</td>
                    <td>{formatDateTime(o.createdAt)}</td>
                    <td>{o.customerName}</td>
                    <td>{o.restaurantName}</td>
                    <td>{deliveryLabels[o.deliveryType]}</td>
                    <td>{o.courierName ?? <span className="muted">—</span>}</td>
                    <td className="num">{formatMoney(o.total)}</td>
                    <td><StatusBadge status={o.status} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
            <Pagination page={orders.data.page} totalPages={orders.data.totalPages} onChange={p => set({ page: String(p) })} />
          </div>
        )}
      {selected && <OrderPanel id={selected} onClose={() => set({ id: null })} onChanged={() => void orders.reload()} />}
    </div>
  )
}
