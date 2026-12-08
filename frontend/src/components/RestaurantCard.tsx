import { Link } from 'react-router-dom'
import type { RestaurantSummary } from '../api/types'
import { cuisineLabels, formatHours, formatMoney } from '../lib/format'
import { Cover } from './ui'

interface Props {
  restaurant: RestaurantSummary
  favorite?: boolean
  onToggleFavorite?: (restaurant: RestaurantSummary) => void
}

export function RestaurantCard({ restaurant: r, favorite, onToggleFavorite }: Props) {
  return (
    <article className={`card restaurant-card ${r.isOpenNow ? '' : 'is-closed'}`}>
      <Link to={`/restaurants/${r.id}`} className="restaurant-link">
        <div className="cover-wrap">
          <Cover cuisine={r.cuisine} name={r.name} imageUrl={r.imageUrl} />
          {!r.isOpenNow && <span className="closed-pill">Зачинено до {formatHours(r.opensAt)}</span>}
          <span className="time-pill">{r.avgDeliveryMinutes} хв</span>
        </div>
        <div className="restaurant-body">
          <div className="restaurant-title">
            <h3>{r.name}</h3>
            <span className="rating" title={`${r.reviewsCount} відгуків`}>★ {r.rating > 0 ? r.rating.toFixed(1) : '—'}</span>
          </div>
          <p className="muted small">{cuisineLabels[r.cuisine] ?? r.cuisine} · {r.address}</p>
          <div className="meta-row">
            <span>Мін. замовлення {formatMoney(r.minOrderAmount)}</span>
            {r.avgDishPrice !== null && <span>~{formatMoney(Math.round(r.avgDishPrice))} за страву</span>}
          </div>
        </div>
      </Link>
      {onToggleFavorite && (
        <button
          className={`fav-btn ${favorite ? 'active' : ''}`}
          onClick={() => onToggleFavorite(r)}
          aria-pressed={favorite}
          aria-label={favorite ? 'Прибрати з улюблених' : 'Додати в улюблені'}
        >
          {favorite ? '♥' : '♡'}
        </button>
      )}
    </article>
  )
}
