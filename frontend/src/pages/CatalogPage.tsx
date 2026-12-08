import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { catalogApi } from '../api/endpoints'
import type { RestaurantFilter, RestaurantSort } from '../api/types'
import { RestaurantCard } from '../components/RestaurantCard'
import { EmptyState, ErrorState, Pagination, Spinner } from '../components/ui'
import { cuisineEmoji, cuisineLabels, plural } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useFavorites } from '../lib/useFavorites'

const sortOptions: { value: RestaurantSort; label: string }[] = [
  { value: 'Rating', label: 'За рейтингом' },
  { value: 'DeliveryTime', label: 'Швидше доставлять' },
  { value: 'PriceAsc', label: 'Спочатку дешевші' },
  { value: 'PriceDesc', label: 'Спочатку дорожчі' },
  { value: 'Name', label: 'За назвою' }
]

const num = (v: string | null) => (v === null || v === '' ? undefined : Number(v))

export function CatalogPage() {
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const favorites = useFavorites()
  const cuisines = useAsync(() => catalogApi.cuisines(), [])

  const filter = useMemo<RestaurantFilter>(() => ({
    search: params.get('search') ?? undefined,
    cuisines: params.getAll('cuisines'),
    minPrice: num(params.get('minPrice')),
    maxPrice: num(params.get('maxPrice')),
    maxDeliveryMinutes: num(params.get('maxDeliveryMinutes')),
    minRating: num(params.get('minRating')),
    openNow: params.get('openNow') === 'true',
    sort: (params.get('sort') as RestaurantSort) ?? 'Rating',
    page: num(params.get('page')) ?? 1,
    pageSize: 12
  }), [params])

  const restaurants = useAsync(() => catalogApi.restaurants(filter), [filter])

  const update = (changes: Record<string, string | string[] | null>, resetPage = true) => {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      next.delete(key)
      if (Array.isArray(value)) value.forEach(v => next.append(key, v))
      else if (value !== null && value !== '') next.set(key, value)
    }
    if (resetPage) next.delete('page')
    setParams(next, { replace: true })
  }

  useEffect(() => {
    const timer = window.setTimeout(() => {
      if ((params.get('search') ?? '') !== search.trim()) update({ search: search.trim() || null })
    }, 350)
    return () => window.clearTimeout(timer)
  }, [search])

  const toggleCuisine = (cuisine: string) => {
    const selected = new Set(filter.cuisines)
    if (selected.has(cuisine)) selected.delete(cuisine)
    else selected.add(cuisine)
    update({ cuisines: [...selected] })
  }

  const hasFilters = [...params.keys()].some(k => k !== 'sort' && k !== 'page')
  const total = restaurants.data?.totalCount ?? 0

  return (
    <div className="catalog">
      <section className="hero">
        <div>
          <h1>Голодні? Привеземо смачне за пів години</h1>
          <p>Найкращі заклади Львова: від вареників до рамену. Бонуси з кожного замовлення.</p>
        </div>
        <div className="search-box">
          <span>🔍</span>
          <input
            type="search"
            placeholder="Заклад або страва…"
            value={search}
            onChange={e => setSearch(e.target.value)}
            aria-label="Пошук закладів"
          />
        </div>
      </section>

      <div className="chips" role="group" aria-label="Кухня">
        {(cuisines.data ?? []).map(c => (
          <button key={c} className={`chip ${filter.cuisines?.includes(c) ? 'active' : ''}`} onClick={() => toggleCuisine(c)}>
            <span>{cuisineEmoji[c]}</span> {cuisineLabels[c] ?? c}
          </button>
        ))}
      </div>

      <div className="catalog-layout">
        <aside className="card filters">
          <h3>Фільтри</h3>
          <label className="check">
            <input type="checkbox" checked={!!filter.openNow} onChange={e => update({ openNow: e.target.checked ? 'true' : null })} />
            <span>Відкриті зараз</span>
          </label>
          <label className="field">
            <span>Мінімальний рейтинг</span>
            <select value={filter.minRating ?? ''} onChange={e => update({ minRating: e.target.value || null })}>
              <option value="">Будь-який</option>
              <option value="3">від 3 ★</option>
              <option value="4">від 4 ★</option>
              <option value="4.5">від 4.5 ★</option>
            </select>
          </label>
          <label className="field">
            <span>Час доставки</span>
            <select value={filter.maxDeliveryMinutes ?? ''} onChange={e => update({ maxDeliveryMinutes: e.target.value || null })}>
              <option value="">Будь-який</option>
              <option value="30">до 30 хв</option>
              <option value="45">до 45 хв</option>
              <option value="60">до 60 хв</option>
            </select>
          </label>
          <div className="field">
            <span>Середня ціна страви, ₴</span>
            <div className="grid-2">
              <input type="number" min={0} placeholder="від" defaultValue={filter.minPrice ?? ''} key={`min-${filter.minPrice}`} onBlur={e => update({ minPrice: e.target.value || null })} />
              <input type="number" min={0} placeholder="до" defaultValue={filter.maxPrice ?? ''} key={`max-${filter.maxPrice}`} onBlur={e => update({ maxPrice: e.target.value || null })} />
            </div>
          </div>
          {hasFilters && (
            <button className="btn btn-ghost btn-block" onClick={() => { setSearch(''); setParams(new URLSearchParams(), { replace: true }) }}>
              Скинути фільтри
            </button>
          )}
        </aside>

        <section>
          <div className="list-head">
            <p className="muted">{restaurants.loading ? 'Шукаємо…' : `Знайдено ${total} ${plural(total, 'заклад', 'заклади', 'закладів')}`}</p>
            <select value={filter.sort} onChange={e => update({ sort: e.target.value })} aria-label="Сортування">
              {sortOptions.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
            </select>
          </div>

          {restaurants.error ? <ErrorState message={restaurants.error.message} onRetry={restaurants.reload} />
            : restaurants.loading && !restaurants.data ? <Spinner />
            : total === 0 ? (
              <EmptyState icon="🍽️" title="Нічого не знайшли">
                <p>Спробуйте змінити запит або фільтри.</p>
              </EmptyState>
            ) : (
              <>
                <div className={`restaurant-grid ${restaurants.loading ? 'is-loading' : ''}`}>
                  {restaurants.data!.items.map(r => (
                    <RestaurantCard
                      key={r.id}
                      restaurant={r}
                      favorite={favorites.isFavorite(r.id)}
                      onToggleFavorite={favorites.enabled ? favorites.toggle : undefined}
                    />
                  ))}
                </div>
                <Pagination
                  page={restaurants.data!.page}
                  totalPages={restaurants.data!.totalPages}
                  onChange={page => update({ page: String(page) }, false)}
                />
              </>
            )}
        </section>
      </div>
    </div>
  )
}
