import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { ordersApi, profileApi } from '../api/endpoints'
import type { CheckoutQuote, CheckoutRequest, DeliveryType, PaymentType } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { useToast } from '../components/Toasts'
import { EmptyState, QuantityStepper, Spinner } from '../components/ui'
import { errorMessage, translate } from '../lib/errors'
import { deliveryLabels, formatMoney, paymentLabels } from '../lib/format'
import { useAsync } from '../lib/useAsync'

const deliveryHints: Record<DeliveryType, string> = {
  Standard: 'Кур’єр привезе за звичайним тарифом',
  Express: 'Пріоритетна доставка, швидше на ~15 хв',
  Pickup: 'Заберете самі — без оплати доставки'
}

export function CartPage() {
  const { cart, busy, update, remove, clear, reload } = useCart()
  const { refreshUser } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const addresses = useAsync(() => profileApi.addresses(), [])

  const [deliveryType, setDeliveryType] = useState<DeliveryType>('Standard')
  const [paymentType, setPaymentType] = useState<PaymentType>('Online')
  const [addressId, setAddressId] = useState<string | null>(null)
  const [comment, setComment] = useState('')
  const [useBonus, setUseBonus] = useState(0)
  const [quote, setQuote] = useState<CheckoutQuote | null>(null)
  const [quoteError, setQuoteError] = useState<string | null>(null)
  const [quoting, setQuoting] = useState(false)
  const [placing, setPlacing] = useState(false)

  useEffect(() => {
    if (addressId || !addresses.data?.length) return
    setAddressId((addresses.data.find(a => a.isDefault) ?? addresses.data[0]).id)
  }, [addresses.data, addressId])

  const request = useMemo<CheckoutRequest>(() => ({
    deliveryType,
    paymentType,
    addressId: deliveryType === 'Pickup' ? null : addressId,
    comment: comment.trim() || null,
    useBonus
  }), [deliveryType, paymentType, addressId, comment, useBonus])

  const cartKey = cart?.items.map(i => `${i.id}:${i.quantity}`).join('|') ?? ''

  useEffect(() => {
    if (!cart || cart.items.length === 0) {
      setQuote(null)
      return
    }
    let cancelled = false
    setQuoting(true)
    const timer = window.setTimeout(async () => {
      try {
        const q = await ordersApi.quote({ ...request, comment: null })
        if (!cancelled) {
          setQuote(q)
          setQuoteError(null)
        }
      } catch (e) {
        if (!cancelled) setQuoteError(errorMessage(e))
      } finally {
        if (!cancelled) setQuoting(false)
      }
    }, 250)
    return () => {
      cancelled = true
      window.clearTimeout(timer)
    }
  }, [cartKey, deliveryType, paymentType, request.addressId, useBonus])

  const place = async () => {
    setPlacing(true)
    try {
      const order = await ordersApi.checkout(request)
      await Promise.all([reload(), refreshUser()])
      toast.success('Замовлення оформлено! Слідкуйте за статусом у реальному часі.')
      navigate(`/orders/${order.id}`, { replace: true })
    } catch (e) {
      toast.error(errorMessage(e, 'Не вдалося оформити замовлення.'))
    } finally {
      setPlacing(false)
    }
  }

  if (!cart) return <Spinner />

  if (cart.items.length === 0) {
    return (
      <EmptyState icon="🛒" title="Кошик порожній">
        <p>Оберіть заклад і додайте щось смачне.</p>
        <Link className="btn btn-primary" to="/">До закладів</Link>
      </EmptyState>
    )
  }

  const maxBonus = quote ? Math.min(quote.availableBonus, Math.floor((quote.subtotal + quote.deliveryFee - quote.discount) / 2)) : 0
  const needsAddress = deliveryType !== 'Pickup' && !addresses.loading && (addresses.data?.length ?? 0) === 0

  return (
    <div className="cart-page">
      <h1>Кошик</h1>
      <div className="cart-layout">
        <section className="card">
          <div className="section-head">
            <h3><Link to={`/restaurants/${cart.restaurantId}`}>{cart.restaurantName}</Link></h3>
            <button className="btn btn-ghost btn-sm" onClick={() => void clear()} disabled={busy}>Очистити</button>
          </div>
          <ul className="cart-items">
            {cart.items.map(item => (
              <li key={item.id} className={item.isAvailable ? '' : 'is-unavailable'}>
                <div>
                  <strong>{item.dishName}</strong>
                  <span className="muted small">{formatMoney(item.unitPrice)} / шт.{!item.isAvailable && ' · немає в наявності'}</span>
                </div>
                <QuantityStepper value={item.quantity} disabled={busy} onChange={v => (v <= 0 ? remove(item.id) : update(item.id, v))} />
                <strong className="cart-item-total">{formatMoney(item.total)}</strong>
                <button className="icon-btn" onClick={() => remove(item.id)} disabled={busy} aria-label={`Видалити ${item.dishName}`}>✕</button>
              </li>
            ))}
          </ul>
          {!cart.meetsMinOrderAmount && (
            <div className="alert alert-warn">
              Мінімальне замовлення в цьому закладі — {formatMoney(cart.minOrderAmount)}. Додайте ще на {formatMoney(cart.minOrderAmount - cart.subtotal)}.
            </div>
          )}

          <h3>Отримання</h3>
          <div className="option-grid">
            {(Object.keys(deliveryLabels) as DeliveryType[]).map(type => (
              <label key={type} className={`option ${deliveryType === type ? 'active' : ''}`}>
                <input type="radio" name="delivery" checked={deliveryType === type} onChange={() => setDeliveryType(type)} />
                <strong>{deliveryLabels[type]}</strong>
                <span className="muted small">{deliveryHints[type]}</span>
              </label>
            ))}
          </div>

          {deliveryType !== 'Pickup' && (
            <div className="field">
              <span>Адреса доставки</span>
              {needsAddress ? (
                <div className="alert alert-warn">У вас ще немає збережених адрес. <Link to="/cabinet/addresses">Додати адресу</Link></div>
              ) : (
                <select value={addressId ?? ''} onChange={e => setAddressId(e.target.value)}>
                  {(addresses.data ?? []).map(a => <option key={a.id} value={a.id}>{a.label}: {a.street}, {a.city}</option>)}
                </select>
              )}
            </div>
          )}

          <h3>Оплата</h3>
          <div className="option-grid two">
            {(Object.keys(paymentLabels) as PaymentType[]).map(type => (
              <label key={type} className={`option ${paymentType === type ? 'active' : ''}`}>
                <input type="radio" name="payment" checked={paymentType === type} onChange={() => setPaymentType(type)} />
                <strong>{type === 'Online' ? '💳' : '💵'} {paymentLabels[type]}</strong>
              </label>
            ))}
          </div>

          <label className="field">
            <span>Коментар до замовлення</span>
            <textarea rows={2} maxLength={500} placeholder="Наприклад: без цибулі, домофон 12" value={comment} onChange={e => setComment(e.target.value)} />
          </label>
        </section>

        <aside className="card summary">
          <h3>Разом</h3>
          {quoteError && <div className="alert alert-error">{quoteError}</div>}
          {quote ? (
            <div className={quoting ? 'is-loading' : ''}>
              <dl className="price-lines">
                <div><dt>Страви</dt><dd>{formatMoney(quote.subtotal)}</dd></div>
                <div><dt>Доставка{quote.deliveryType !== 'Pickup' && quote.distanceKm > 0 ? ` · ${quote.distanceKm.toFixed(1)} км` : ''}</dt><dd>{quote.deliveryFee === 0 ? 'безкоштовно' : formatMoney(quote.deliveryFee)}</dd></div>
                {quote.adjustments.map(a => (
                  <div key={a.code} className="discount"><dt>{a.description}</dt><dd>−{formatMoney(Math.abs(a.amount))}</dd></div>
                ))}
              </dl>
              {quote.availableBonus > 0 && (
                <div className="bonus-box">
                  <div className="bonus-head">
                    <span>Списати бонуси</span>
                    <span className="muted small">доступно {quote.availableBonus}</span>
                  </div>
                  <input type="range" min={0} max={Math.max(0, maxBonus)} step={1} value={Math.min(useBonus, maxBonus)} onChange={e => setUseBonus(Number(e.target.value))} />
                  <div className="bonus-head">
                    <span className="muted small">до 50% від суми</span>
                    <strong>{Math.min(useBonus, maxBonus)} ₴</strong>
                  </div>
                </div>
              )}
              <div className="total-line">
                <span>До сплати</span>
                <strong>{formatMoney(quote.total)}</strong>
              </div>
              <p className="muted small">⏱ Орієнтовно {quote.estimatedMinutes} хв</p>
              {quote.validationError && <div className="alert alert-warn">{translate(quote.validationError)}</div>}
              <button className="btn btn-primary btn-block btn-lg" disabled={!quote.canPlaceOrder || placing || quoting || busy || needsAddress} onClick={() => void place()}>
                {placing ? 'Оформлюємо…' : paymentType === 'Online' ? `Оплатити ${formatMoney(quote.total)}` : 'Оформити замовлення'}
              </button>
            </div>
          ) : !quoteError && <Spinner label="Рахуємо вартість…" />}
        </aside>
      </div>
    </div>
  )
}
