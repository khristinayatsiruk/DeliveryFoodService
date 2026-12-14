import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { adminApi } from '../../api/adminEndpoints'
import type { DishRequest, RestaurantRequest } from '../../api/adminTypes'
import type { Dish, MenuCategory, RestaurantDetails } from '../../api/types'
import { LocationPicker, LVIV_CENTER } from '../../components/maps'
import { useToast } from '../../components/Toasts'
import { BackLink, Cover, EmptyState, ErrorState, Modal, Spinner } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { cuisineEmoji, cuisineLabels, formatHours, formatMoney } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'

const cuisines = Object.keys(cuisineLabels)

const emptyRestaurant: RestaurantRequest = {
  name: '',
  description: '',
  cuisine: cuisines[0],
  address: '',
  latitude: LVIV_CENTER[0],
  longitude: LVIV_CENTER[1],
  avgDeliveryMinutes: 40,
  minOrderAmount: 200,
  opensAt: '10:00',
  closesAt: '22:00',
  isActive: true,
  imageUrl: ''
}

const toRequest = (r: RestaurantDetails): RestaurantRequest => ({
  name: r.name,
  description: r.description ?? '',
  cuisine: r.cuisine,
  address: r.address,
  latitude: r.latitude,
  longitude: r.longitude,
  avgDeliveryMinutes: r.avgDeliveryMinutes,
  minOrderAmount: r.minOrderAmount,
  opensAt: formatHours(r.opensAt),
  closesAt: formatHours(r.closesAt),
  isActive: r.isActive,
  imageUrl: r.imageUrl ?? ''
})

const clean = (r: RestaurantRequest): RestaurantRequest => ({
  ...r,
  name: r.name.trim(),
  address: r.address.trim(),
  description: r.description?.trim() || null,
  imageUrl: r.imageUrl?.trim() || null
})

export function AdminRestaurantsPage() {
  const [search, setSearch] = useState('')
  const [query, setQuery] = useState('')
  const restaurants = useAsync(() => adminApi.restaurants(1, query || undefined), [query])

  return (
    <div className="admin-page">
      <div className="admin-head">
        <h1>Заклади й меню</h1>
        <Link to="/admin/restaurants/new" className="btn btn-primary">+ Новий заклад</Link>
      </div>
      <form className="toolbar" onSubmit={e => { e.preventDefault(); setQuery(search.trim()) }}>
        <input type="search" placeholder="Пошук за назвою чи адресою" value={search} onChange={e => setSearch(e.target.value)} />
        <button className="btn">Знайти</button>
      </form>
      {restaurants.error ? <ErrorState message={restaurants.error.message} onRetry={restaurants.reload} />
        : !restaurants.data ? <Spinner />
        : restaurants.data.items.length === 0 ? <EmptyState icon="🍽️" title="Закладів не знайдено" />
        : (
          <div className="card table-card">
            <table className="table">
              <thead><tr><th>Заклад</th><th>Кухня</th><th>Години</th><th className="num">Мін. замовлення</th><th className="num">Рейтинг</th><th>Стан</th></tr></thead>
              <tbody>
                {restaurants.data.items.map(r => (
                  <tr key={r.id} className={r.isActive ? '' : 'inactive'}>
                    <td><Link to={`/admin/restaurants/${r.id}`}><strong>{r.name}</strong></Link><br /><span className="muted small">{r.address}</span></td>
                    <td>{cuisineEmoji[r.cuisine]} {cuisineLabels[r.cuisine] ?? r.cuisine}</td>
                    <td>{formatHours(r.opensAt)}–{formatHours(r.closesAt)}</td>
                    <td className="num">{formatMoney(r.minOrderAmount)}</td>
                    <td className="num">{r.reviewsCount > 0 ? `★ ${r.rating.toFixed(1)} (${r.reviewsCount})` : '—'}</td>
                    <td>{!r.isActive ? <span className="badge">вимкнено</span> : r.isOpenNow ? <span className="badge status-delivered">відчинено</span> : <span className="badge status-created">зачинено</span>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
    </div>
  )
}

function RestaurantForm({ initial, onSubmit, submitLabel }: { initial: RestaurantRequest; onSubmit: (r: RestaurantRequest) => Promise<void>; submitLabel: string }) {
  const [form, setForm] = useState(initial)
  const [busy, setBusy] = useState(false)
  const set = <K extends keyof RestaurantRequest>(key: K, value: RestaurantRequest[K]) => setForm(f => ({ ...f, [key]: value }))

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    setBusy(true)
    try {
      await onSubmit(clean(form))
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="card form" onSubmit={e => void submit(e)}>
      <div className="grid-2">
        <label className="field"><span>Назва</span><input required minLength={2} value={form.name} onChange={e => set('name', e.target.value)} /></label>
        <label className="field">
          <span>Кухня</span>
          <select value={form.cuisine} onChange={e => set('cuisine', e.target.value)}>
            {cuisines.map(c => <option key={c} value={c}>{cuisineEmoji[c]} {cuisineLabels[c]}</option>)}
          </select>
        </label>
      </div>
      <label className="field"><span>Опис</span><textarea rows={3} value={form.description ?? ''} onChange={e => set('description', e.target.value)} /></label>
      <label className="field"><span>Адреса</span><input required value={form.address} onChange={e => set('address', e.target.value)} /></label>
      <div className="field">
        <span>Розташування на карті</span>
        <LocationPicker value={{ latitude: form.latitude, longitude: form.longitude }} onChange={p => setForm(f => ({ ...f, ...p }))} />
      </div>
      <div className="grid-4">
        <label className="field"><span>Відчиняється</span><input type="time" required value={form.opensAt} onChange={e => set('opensAt', e.target.value)} /></label>
        <label className="field"><span>Зачиняється</span><input type="time" required value={form.closesAt} onChange={e => set('closesAt', e.target.value)} /></label>
        <label className="field"><span>Доставка, хв</span><input type="number" min={5} max={240} required value={form.avgDeliveryMinutes} onChange={e => set('avgDeliveryMinutes', Number(e.target.value))} /></label>
        <label className="field"><span>Мін. замовлення, ₴</span><input type="number" min={0} step="1" required value={form.minOrderAmount} onChange={e => set('minOrderAmount', Number(e.target.value))} /></label>
      </div>
      <label className="field"><span>Посилання на фото (необов’язково)</span><input type="url" value={form.imageUrl ?? ''} onChange={e => set('imageUrl', e.target.value)} placeholder="https://…" /></label>
      <label className="check"><input type="checkbox" checked={form.isActive} onChange={e => set('isActive', e.target.checked)} /><span>Заклад активний і показується клієнтам</span></label>
      <div className="form-actions"><button className="btn btn-primary" disabled={busy}>{submitLabel}</button></div>
    </form>
  )
}

export function AdminRestaurantNewPage() {
  const toast = useToast()
  const navigate = useNavigate()

  return (
    <div className="admin-page narrow">
      <BackLink to="/admin/restaurants">До закладів</BackLink>
      <h1>Новий заклад</h1>
      <RestaurantForm initial={emptyRestaurant} submitLabel="Створити" onSubmit={async r => {
        try {
          const created = await adminApi.createRestaurant(r)
          toast.success('Заклад створено. Тепер додайте меню.')
          navigate(`/admin/restaurants/${created.id}`, { replace: true })
        } catch (e) {
          toast.error(errorMessage(e))
        }
      }} />
    </div>
  )
}

const emptyDish = (categoryId: string): DishRequest => ({ categoryId, name: '', description: '', price: 100, weightGrams: null, imageUrl: '', isAvailable: true })

function DishForm({ restaurant, dish, categoryId, onClose, onSaved }: { restaurant: RestaurantDetails; dish: Dish | null; categoryId: string; onClose: () => void; onSaved: () => void }) {
  const toast = useToast()
  const [form, setForm] = useState<DishRequest>(dish ? { ...dish, description: dish.description ?? '', imageUrl: dish.imageUrl ?? '' } : emptyDish(categoryId))
  const [busy, setBusy] = useState(false)
  const set = <K extends keyof DishRequest>(key: K, value: DishRequest[K]) => setForm(f => ({ ...f, [key]: value }))

  const save = async () => {
    setBusy(true)
    const payload = { ...form, name: form.name.trim(), description: form.description?.trim() || null, imageUrl: form.imageUrl?.trim() || null }
    try {
      if (dish) await adminApi.updateDish(dish.id, payload)
      else await adminApi.createDish(restaurant.id, payload)
      toast.success('Страву збережено.')
      onSaved()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={dish ? 'Редагувати страву' : 'Нова страва'} onClose={onClose} footer={
      <>
        <button className="btn btn-ghost" onClick={onClose}>Скасувати</button>
        <button className="btn btn-primary" disabled={busy || form.name.trim().length < 2 || !(form.price > 0)} onClick={() => void save()}>Зберегти</button>
      </>
    }>
      <label className="field"><span>Назва</span><input value={form.name} onChange={e => set('name', e.target.value)} /></label>
      <label className="field"><span>Опис</span><textarea rows={2} value={form.description ?? ''} onChange={e => set('description', e.target.value)} /></label>
      <div className="grid-3">
        <label className="field"><span>Ціна, ₴</span><input type="number" min={0.01} step="0.01" value={form.price} onChange={e => set('price', Number(e.target.value))} /></label>
        <label className="field"><span>Вага, г</span><input type="number" min={1} value={form.weightGrams ?? ''} onChange={e => set('weightGrams', e.target.value ? Number(e.target.value) : null)} /></label>
        <label className="field">
          <span>Категорія</span>
          <select value={form.categoryId} onChange={e => set('categoryId', e.target.value)}>
            {restaurant.menu.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </label>
      </div>
      <label className="field"><span>Посилання на фото</span><input type="url" value={form.imageUrl ?? ''} onChange={e => set('imageUrl', e.target.value)} placeholder="https://…" /></label>
      <label className="check"><input type="checkbox" checked={form.isAvailable} onChange={e => set('isAvailable', e.target.checked)} /><span>Є в наявності</span></label>
    </Modal>
  )
}

function CategoryBlock({ restaurant, category, onChanged, onAddDish, onEditDish }: {
  restaurant: RestaurantDetails
  category: MenuCategory
  onChanged: () => void
  onAddDish: (categoryId: string) => void
  onEditDish: (dish: Dish) => void
}) {
  const toast = useToast()
  const [renaming, setRenaming] = useState(false)
  const [name, setName] = useState(category.name)
  const [confirm, setConfirm] = useState<{ title: string; run: () => Promise<void> } | null>(null)

  const run = async (action: () => Promise<unknown>, success?: string) => {
    try {
      await action()
      if (success) toast.success(success)
      onChanged()
    } catch (e) {
      toast.error(errorMessage(e))
    }
  }

  return (
    <section className="card menu-admin">
      <div className="section-head">
        {renaming ? (
          <form className="inline-form" onSubmit={e => { e.preventDefault(); setRenaming(false); void run(() => adminApi.updateCategory(restaurant.id, category.id, name.trim(), category.sortOrder)) }}>
            <input autoFocus value={name} onChange={e => setName(e.target.value)} />
            <button className="btn btn-sm btn-primary" disabled={!name.trim()}>OK</button>
            <button type="button" className="btn btn-sm btn-ghost" onClick={() => { setRenaming(false); setName(category.name) }}>✕</button>
          </form>
        ) : <h3>{category.name} <span className="muted small">· {category.dishes.length}</span></h3>}
        <div className="row-actions">
          <button className="btn btn-sm" onClick={() => onAddDish(category.id)}>+ Страва</button>
          <button className="btn btn-sm btn-ghost" onClick={() => setRenaming(true)}>Перейменувати</button>
          <button className="btn btn-sm btn-ghost danger" onClick={() => setConfirm({
            title: `Видалити категорію «${category.name}»?`,
            run: () => run(() => adminApi.deleteCategory(restaurant.id, category.id), 'Категорію видалено.')
          })}>Видалити</button>
        </div>
      </div>
      {category.dishes.length === 0 ? <p className="muted">У категорії ще немає страв.</p> : (
        <table className="table compact menu-table">
          <colgroup>
            <col />
            <col className="col-weight" />
            <col className="col-price" />
            <col className="col-stock" />
            <col className="col-actions" />
          </colgroup>
          <tbody>
            {category.dishes.map(d => (
              <tr key={d.id} className={d.isAvailable ? '' : 'inactive'}>
                <td><strong>{d.name}</strong>{d.description && <><br /><span className="muted small">{d.description}</span></>}</td>
                <td className="num">{d.weightGrams ? `${d.weightGrams} г` : ''}</td>
                <td className="num">{formatMoney(d.price)}</td>
                <td>
                  <label className="switch" title="Наявність">
                    <input type="checkbox" checked={d.isAvailable} onChange={e => void run(() => adminApi.setDishAvailability(d.id, e.target.checked))} />
                    <span>{d.isAvailable ? 'в наявності' : 'немає'}</span>
                  </label>
                </td>
                <td className="num row-actions">
                  <button className="btn btn-sm btn-ghost" onClick={() => onEditDish(d)}>Змінити</button>
                  <button className="btn btn-sm btn-ghost danger" onClick={() => setConfirm({
                    title: `Видалити «${d.name}»?`,
                    run: () => run(() => adminApi.deleteDish(d.id), 'Страву видалено.')
                  })}>✕</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {confirm && (
        <Modal title={confirm.title} onClose={() => setConfirm(null)} footer={
          <>
            <button className="btn btn-ghost" onClick={() => setConfirm(null)}>Ні</button>
            <button className="btn btn-danger" onClick={() => { const c = confirm; setConfirm(null); void c.run() }}>Видалити</button>
          </>
        }>
          <p>Цю дію не можна скасувати. Страви, які вже є в замовленнях, залишаться в історії замовлень.</p>
        </Modal>
      )}
    </section>
  )
}

export function AdminRestaurantEditPage() {
  const { id = '' } = useParams()
  const toast = useToast()
  const restaurant = useAsync(() => adminApi.restaurant(id), [id])
  const [tab, setTab] = useState<'menu' | 'info'>('menu')
  const [dishEditor, setDishEditor] = useState<{ dish: Dish | null; categoryId: string } | null>(null)
  const [newCategory, setNewCategory] = useState('')

  if (restaurant.error) return <ErrorState message={restaurant.error.message} onRetry={restaurant.reload} />
  if (!restaurant.data) return <Spinner />
  const r = restaurant.data

  const addCategory = async (e: React.FormEvent) => {
    e.preventDefault()
    try {
      await adminApi.createCategory(r.id, newCategory.trim(), (r.menu.at(-1)?.sortOrder ?? 0) + 1)
      setNewCategory('')
      void restaurant.reload()
    } catch (err) {
      toast.error(errorMessage(err))
    }
  }

  return (
    <div className="admin-page">
      <BackLink to="/admin/restaurants">До закладів</BackLink>
      <div className="restaurant-admin-head">
        <Cover cuisine={r.cuisine} name={r.name} imageUrl={r.imageUrl} className="thumb" />
        <div>
          <h1>{r.name} {!r.isActive && <span className="badge">вимкнено</span>}</h1>
          <p className="muted">{cuisineLabels[r.cuisine]} · {r.address} · {formatHours(r.opensAt)}–{formatHours(r.closesAt)}</p>
        </div>
        {r.isActive && <Link className="btn btn-ghost" to={`/restaurants/${r.id}`} target="_blank">Переглянути на сайті ↗</Link>}
      </div>
      <div className="tabs">
        <button className={tab === 'menu' ? 'active' : ''} onClick={() => setTab('menu')}>Меню</button>
        <button className={tab === 'info' ? 'active' : ''} onClick={() => setTab('info')}>Інформація</button>
      </div>

      {tab === 'info' ? (
        <RestaurantForm key={r.id + r.name} initial={toRequest(r)} submitLabel="Зберегти зміни" onSubmit={async data => {
          try {
            restaurant.setData(await adminApi.updateRestaurant(r.id, data))
            toast.success('Зміни збережено.')
          } catch (e) {
            toast.error(errorMessage(e))
          }
        }} />
      ) : (
        <>
          {r.menu.length === 0 && <EmptyState icon="📋" title="Меню порожнє">Спершу додайте категорію, наприклад «Піца» або «Напої».</EmptyState>}
          {r.menu.map(c => (
            <CategoryBlock key={c.id} restaurant={r} category={c} onChanged={() => void restaurant.reload()}
              onAddDish={categoryId => setDishEditor({ dish: null, categoryId })}
              onEditDish={dish => setDishEditor({ dish, categoryId: dish.categoryId })} />
          ))}
          <form className="card inline-form" onSubmit={e => void addCategory(e)}>
            <input placeholder="Назва нової категорії" value={newCategory} onChange={e => setNewCategory(e.target.value)} maxLength={100} />
            <button className="btn" disabled={!newCategory.trim()}>+ Додати категорію</button>
          </form>
        </>
      )}

      {dishEditor && (
        <DishForm restaurant={r} dish={dishEditor.dish} categoryId={dishEditor.categoryId}
          onClose={() => setDishEditor(null)} onSaved={() => { setDishEditor(null); void restaurant.reload() }} />
      )}
    </div>
  )
}
