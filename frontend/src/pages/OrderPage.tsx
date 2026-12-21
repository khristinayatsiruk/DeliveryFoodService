import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { cartApi, catalogApi, ordersApi } from '../api/endpoints'
import type { OrderDetails, OrderStatus, PaymentType } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { useToast } from '../components/Toasts'
import { OrderTrackingCard } from '../components/OrderTrackingCard'
import { BackLink, EmptyState, ErrorState, Modal, Spinner, StatusBadge } from '../components/ui'
import { errorMessage } from '../lib/errors'
import { deliveryLabels, formatDateTime, formatMoney, formatTime, paymentLabels, paymentStatusLabels, shortId, statusLabels } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useOrderUpdates } from '../notifications/NotificationsContext'

const deliverySteps: OrderStatus[] = ['Created', 'Accepted', 'Preparing', 'Delivering', 'Delivered']
const pickupSteps: OrderStatus[] = ['Created', 'Accepted', 'Preparing', 'Delivered']

function Timeline({ order }: { order: OrderDetails }) {
  const steps = order.deliveryType === 'Pickup' ? pickupSteps : deliverySteps
  const reached = new Map(order.history.map(h => [h.status, h.changedAt]))
  const cancelled = order.status === 'Cancelled'
  const currentIndex = steps.indexOf(order.status)

  return (
    <ol className={`timeline ${cancelled ? 'is-cancelled' : ''}`}>
      {steps.map((step, i) => {
        const at = reached.get(step)
        const state = at ? (i === currentIndex ? 'current' : 'done') : 'todo'
        return (
          <li key={step} className={state}>
            <span className="dot" />
            <span className="label">{step === 'Delivered' && order.deliveryType === 'Pickup' ? 'Видано' : statusLabels[step]}</span>
            {at && <span className="muted small">{formatTime(at)}</span>}
          </li>
        )
      })}
      {cancelled && (
        <li className="current cancelled">
          <span className="dot" />
          <span className="label">Скасовано</span>
          <span className="muted small">{formatTime(reached.get('Cancelled') ?? order.createdAt)}</span>
        </li>
      )}
    </ol>
  )
}

function ReviewForm({ order, onClose, onSubmitted }: { order: OrderDetails; onClose: () => void; onSubmitted: () => void }) {
  const toast = useToast()
  const [rating, setRating] = useState(5)
  const [text, setText] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async () => {
    setBusy(true)
    try {
      await catalogApi.addReview(order.restaurantId, order.id, rating, text.trim() || null)
      toast.success('Дякуємо за відгук!')
      onSubmitted()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={`Відгук про «${order.restaurantName}»`}
      onClose={onClose}
      footer={<button className="btn btn-primary" disabled={busy} onClick={() => void submit()}>Надіслати</button>}
    >
      <div className="rating-input" role="radiogroup" aria-label="Оцінка">
        {[1, 2, 3, 4, 5].map(i => (
          <button key={i} className={i <= rating ? 'on' : ''} onClick={() => setRating(i)} aria-label={`${i} з 5`}>★</button>
        ))}
      </div>
      <label className="field">
        <span>Що сподобалось або ні?</span>
        <textarea rows={4} maxLength={2000} value={text} onChange={e => setText(e.target.value)} />
      </label>
    </Modal>
  )
}

export function OrderPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const toast = useToast()
  const { refreshUser } = useAuth()
  const { setCart } = useCart()
  const { data: order, error, loading, reload, setData } = useAsync(() => ordersApi.get(id), [id])
  const [busy, setBusy] = useState(false)
  const [confirmCancel, setConfirmCancel] = useState(false)
  const [reorderOpen, setReorderOpen] = useState(false)
  const [reviewOpen, setReviewOpen] = useState(false)
  const [reviewed, setReviewed] = useState(false)

  useOrderUpdates(update => {
    if (update.orderId === id) void reload()
  })

  const act = async (action: () => Promise<void>) => {
    setBusy(true)
    try {
      await action()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  if (loading && !order) return <Spinner />
  if (error) return error.status === 404
    ? <EmptyState icon="🔍" title="Замовлення не знайдено"><BackLink to="/orders">До замовлень</BackLink></EmptyState>
    : <ErrorState message={error.message} onRetry={reload} />
  if (!order) return null

  const cancel = () => act(async () => {
    setConfirmCancel(false)
    const updated = await ordersApi.cancel(order.id)
    setData(updated)
    await refreshUser()
    toast.show(order.paymentType === 'Online' ? 'Замовлення скасовано, кошти повернуться на картку.' : 'Замовлення скасовано.')
  })

  const reorder = (paymentType: PaymentType) => act(async () => {
    setReorderOpen(false)
    const created = await ordersApi.reorder(order.id, paymentType)
    await refreshUser()
    toast.success('Нове замовлення оформлено!')
    navigate(`/orders/${created.id}`)
  })

  const toCart = () => act(async () => {
    const result = await cartApi.fromOrder(order.id)
    setCart(result.cart)
    if (result.skippedDishes.length) toast.show(`Немає в наявності: ${result.skippedDishes.join(', ')}`)
    navigate('/cart')
  })

  return (
    <div className="order-page">
      <BackLink to="/orders">Мої замовлення</BackLink>
      <div className="order-head">
        <div>
          <h1>Замовлення №{shortId(order.id)}</h1>
          <p className="muted">
            <Link to={`/restaurants/${order.restaurantId}`}>{order.restaurantName}</Link> · {formatDateTime(order.createdAt)}
          </p>
        </div>
        <StatusBadge status={order.status} />
      </div>

      <div className="order-layout">
        <div className="stack">
          <section className="card">
            <Timeline order={order} />
            {order.estimatedDeliveryAt && !['Delivered', 'Cancelled'].includes(order.status) && (
              <p className="eta">
                {order.deliveryType === 'Pickup' ? 'Буде готове орієнтовно о ' : 'Орієнтовний час доставки: '}
                <strong>{formatTime(order.estimatedDeliveryAt)}</strong>
              </p>
            )}
          </section>

          {order.deliveryType !== 'Pickup' && order.status !== 'Cancelled' && (order.courierId || order.status !== 'Delivered') && (
            <OrderTrackingCard orderId={order.id} />
          )}

          <section className="card">
            <h3>Склад замовлення</h3>
            <ul className="order-items">
              {order.items.map(item => (
                <li key={item.dishId}>
                  <span>{item.quantity} × {item.dishName}</span>
                  <span>{formatMoney(item.total)}</span>
                </li>
              ))}
            </ul>
            <dl className="price-lines">
              <div><dt>Страви</dt><dd>{formatMoney(order.subtotal)}</dd></div>
              <div><dt>Доставка</dt><dd>{order.deliveryFee === 0 ? 'безкоштовно' : formatMoney(order.deliveryFee)}</dd></div>
              {order.discount > 0 && <div className="discount"><dt>Знижка</dt><dd>−{formatMoney(order.discount)}</dd></div>}
              {order.bonusUsed > 0 && <div className="discount"><dt>Бонуси</dt><dd>−{formatMoney(order.bonusUsed)}</dd></div>}
            </dl>
            <div className="total-line"><span>Разом</span><strong>{formatMoney(order.total)}</strong></div>
          </section>
        </div>

        <aside className="stack">
          <section className="card">
            <h3>Деталі</h3>
            <dl className="details">
              <div><dt>Отримання</dt><dd>{deliveryLabels[order.deliveryType]}</dd></div>
              {order.deliveryAddress && <div><dt>Адреса</dt><dd>{order.deliveryAddress}</dd></div>}
              <div><dt>Оплата</dt><dd>{paymentLabels[order.paymentType]}</dd></div>
              {order.paymentStatus && <div><dt>Статус оплати</dt><dd>{paymentStatusLabels[order.paymentStatus] ?? order.paymentStatus}</dd></div>}
              {order.comment && <div><dt>Коментар</dt><dd>{order.comment}</dd></div>}
            </dl>
          </section>

          <section className="card actions">
            <button className="btn btn-primary btn-block" disabled={busy} onClick={() => setReorderOpen(true)}>🔁 Повторити замовлення</button>
            <button className="btn btn-block" disabled={busy} onClick={() => void toCart()}>Змінити й замовити знову</button>
            {order.status === 'Delivered' && !reviewed && (
              <button className="btn btn-block" disabled={busy} onClick={() => setReviewOpen(true)}>★ Залишити відгук</button>
            )}
            {order.status !== 'Delivered' && order.status !== 'Cancelled' && (
              <p className="muted small">Відгук можна буде залишити, коли замовлення отримає статус «{statusLabels.Delivered}».</p>
            )}
            {order.canBeCancelled && (
              <button className="btn btn-danger btn-block" disabled={busy} onClick={() => setConfirmCancel(true)}>Скасувати замовлення</button>
            )}
          </section>
        </aside>
      </div>

      {confirmCancel && (
        <Modal
          title="Скасувати замовлення?"
          onClose={() => setConfirmCancel(false)}
          footer={
            <>
              <button className="btn btn-ghost" onClick={() => setConfirmCancel(false)}>Ні</button>
              <button className="btn btn-danger" onClick={() => void cancel()}>Так, скасувати</button>
            </>
          }
        >
          <p>Заклад ще не почав готувати, тому замовлення можна скасувати.{order.paymentType === 'Online' && ' Оплату буде повернено на картку.'}{order.bonusUsed > 0 && ' Списані бонуси повернуться на рахунок.'}</p>
        </Modal>
      )}

      {reorderOpen && (
        <Modal title="Повторити замовлення" onClose={() => setReorderOpen(false)}>
          <p>Ті самі страви з «{order.restaurantName}», {deliveryLabels[order.deliveryType].toLowerCase()} {order.deliveryAddress ? `на ${order.deliveryAddress}` : ''}. Ціни — актуальні з меню.</p>
          <div className="option-grid two">
            <button className="option" onClick={() => void reorder('Online')}><strong>💳 Оплатити онлайн</strong></button>
            <button className="option" onClick={() => void reorder('Cash')}><strong>💵 Готівкою</strong></button>
          </div>
        </Modal>
      )}

      {reviewOpen && <ReviewForm order={order} onClose={() => setReviewOpen(false)} onSubmitted={() => { setReviewOpen(false); setReviewed(true) }} />}
    </div>
  )
}
