import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { catalogApi } from '../api/endpoints'
import type { Dish, Review } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useCart } from '../cart/CartContext'
import { BackLink, Cover, EmptyState, ErrorState, QuantityStepper, Spinner, Stars } from '../components/ui'
import { cuisineLabels, formatDateTime, formatHours, formatMoney, plural } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useFavorites } from '../lib/useFavorites'

function DishCard({ dish, closed }: { dish: Dish; closed: boolean }) {
  const { user, isCustomer } = useAuth()
  const { add, update, remove, quantityOf, cart, busy } = useCart()
  const navigate = useNavigate()
  const location = useLocation()
  const quantity = quantityOf(dish.id)
  const cartItem = cart?.items.find(i => i.dishId === dish.id)

  const onAdd = () => {
    if (!user) navigate('/login', { state: { from: location.pathname } })
    else void add(dish.id, dish.name)
  }

  return (
    <article className={`card dish-card ${dish.isAvailable ? '' : 'is-unavailable'}`}>
      <div className="dish-info">
        <h4>{dish.name}</h4>
        {dish.description && <p className="muted small">{dish.description}</p>}
        <div className="dish-meta">
          <strong>{formatMoney(dish.price)}</strong>
          {dish.weightGrams && <span className="muted small">{dish.weightGrams} г</span>}
        </div>
      </div>
      <div className="dish-action">
        {!dish.isAvailable ? <span className="muted small">Немає в наявності</span>
          : user && !isCustomer ? null
          : quantity > 0 && cartItem ? (
            <QuantityStepper
              value={quantity}
              disabled={busy}
              onChange={v => (v <= 0 ? remove(cartItem.id) : update(cartItem.id, v))}
            />
          ) : (
            <button className="btn btn-primary btn-sm" onClick={onAdd} disabled={busy} title={closed ? 'Заклад зараз зачинений, але страву можна додати в кошик' : undefined}>
              + Додати
            </button>
          )}
      </div>
    </article>
  )
}

function Reviews({ restaurantId, total }: { restaurantId: string; total: number }) {
  const [page, setPage] = useState(1)
  const [items, setItems] = useState<Review[]>([])
  const reviews = useAsync(async () => {
    const result = await catalogApi.reviews(restaurantId, page)
    setItems(prev => (page === 1 ? result.items : [...prev, ...result.items]))
    return result
  }, [restaurantId, page])

  if (total === 0) return <p className="muted">Ще немає відгуків. Замовте й станьте першим!</p>
  if (reviews.error) return <ErrorState message={reviews.error.message} onRetry={reviews.reload} />

  return (
    <div className="reviews">
      {items.map(r => (
        <div key={r.id} className="review">
          <div className="review-head">
            <strong>{r.authorName}</strong>
            <Stars value={r.rating} />
            <span className="muted small">{formatDateTime(r.createdAt)}</span>
          </div>
          {r.text && <p>{r.text}</p>}
        </div>
      ))}
      {reviews.loading && <Spinner />}
      {reviews.data && page < reviews.data.totalPages && !reviews.loading && (
        <button className="btn btn-ghost" onClick={() => setPage(p => p + 1)}>Показати ще</button>
      )}
    </div>
  )
}

export function RestaurantPage() {
  const { id = '' } = useParams()
  const { data: r, error, loading, reload } = useAsync(() => catalogApi.restaurant(id), [id])
  const favorites = useFavorites()
  const { cart } = useCart()

  if (loading && !r) return <Spinner />
  if (error) return error.status === 404
    ? <EmptyState icon="🔍" title="Заклад не знайдено"><BackLink to="/">До каталогу</BackLink></EmptyState>
    : <ErrorState message={error.message} onRetry={reload} />
  if (!r) return null

  const categories = r.menu.filter(c => c.dishes.length > 0)
  const cartHere = cart && cart.restaurantId === r.id && cart.totalQuantity > 0

  return (
    <div className="restaurant-page">
      <BackLink to="/">Усі заклади</BackLink>
      <section className="restaurant-hero card">
        <Cover cuisine={r.cuisine} name={r.name} imageUrl={r.imageUrl} className="cover-hero" />
        <div className="restaurant-hero-body">
          <div className="restaurant-title">
            <h1>{r.name}</h1>
            {favorites.enabled && (
              <button className={`fav-btn inline ${favorites.isFavorite(r.id) ? 'active' : ''}`} onClick={() => favorites.toggle(r)}>
                {favorites.isFavorite(r.id) ? '♥ В улюблених' : '♡ В улюблені'}
              </button>
            )}
          </div>
          {r.description && <p>{r.description}</p>}
          <div className="facts">
            <span><Stars value={r.rating} /> {r.rating > 0 ? r.rating.toFixed(1) : '—'} · {r.reviewsCount} {plural(r.reviewsCount, 'відгук', 'відгуки', 'відгуків')}</span>
            <span>🍴 {cuisineLabels[r.cuisine] ?? r.cuisine}</span>
            <span>⏱ ~{r.avgDeliveryMinutes} хв</span>
            <span>🕒 {formatHours(r.opensAt)}–{formatHours(r.closesAt)}</span>
            <span>📍 {r.address}</span>
            <span>Мін. замовлення {formatMoney(r.minOrderAmount)}</span>
          </div>
          {!r.isOpenNow && <div className="alert alert-warn">Зараз заклад зачинений. Оформити замовлення можна з {formatHours(r.opensAt)}.</div>}
        </div>
      </section>

      {categories.length > 0 && (
        <nav className="category-nav">
          {categories.map(c => <a key={c.id} href={`#cat-${c.id}`}>{c.name}</a>)}
        </nav>
      )}

      {categories.length === 0 ? <EmptyState icon="📋" title="Меню ще наповнюється" /> : categories.map(c => (
        <section key={c.id} id={`cat-${c.id}`} className="menu-section">
          <h2>{c.name}</h2>
          <div className="dish-grid">
            {c.dishes.map(d => <DishCard key={d.id} dish={d} closed={!r.isOpenNow} />)}
          </div>
        </section>
      ))}

      <section className="menu-section">
        <h2>Відгуки</h2>
        <p className="muted small">
          Відгук можна залишити після отримання замовлення: <Link to="/orders">Мої замовлення</Link> → доставлене замовлення → «Залишити відгук».
        </p>
        <Reviews restaurantId={r.id} total={r.reviewsCount} />
      </section>

      {cartHere && (
        <Link to="/cart" className="floating-cart">
          <span>🛒 {cart!.totalQuantity} {plural(cart!.totalQuantity, 'страва', 'страви', 'страв')}</span>
          <strong>{formatMoney(cart!.subtotal)} → До кошика</strong>
        </Link>
      )}
    </div>
  )
}
