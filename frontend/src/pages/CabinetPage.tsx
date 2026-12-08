import { useState, type FormEvent } from 'react'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { cabinetApi, favoritesApi, loyaltyApi, profileApi } from '../api/endpoints'
import type { Address, AddressRequest, LoyaltySummary } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { RestaurantCard } from '../components/RestaurantCard'
import { useToast } from '../components/Toasts'
import { EmptyState, ErrorState, Modal, Pagination, Spinner } from '../components/ui'
import { errorMessage } from '../lib/errors'
import { cardLabels, formatDateTime, formatMoney, plural, transactionLabels } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { OrderRow } from './OrdersPage'

export function CabinetLayout() {
  return (
    <div className="cabinet">
      <h1>Особистий кабінет</h1>
      <nav className="tabs">
        <NavLink to="/cabinet" end>Огляд</NavLink>
        <NavLink to="/cabinet/profile">Профіль</NavLink>
        <NavLink to="/cabinet/addresses">Адреси</NavLink>
        <NavLink to="/cabinet/loyalty">Бонуси</NavLink>
        <NavLink to="/cabinet/favorites">Улюблені</NavLink>
      </nav>
      <Outlet />
    </div>
  )
}

function LoyaltyCard({ loyalty }: { loyalty: LoyaltySummary }) {
  const progress = loyalty.nextCard && loyalty.ordersToNextCard !== null
    ? Math.round((loyalty.deliveredOrders / (loyalty.deliveredOrders + loyalty.ordersToNextCard)) * 100)
    : 100

  return (
    <div className={`loyalty-card card-${loyalty.card.toLowerCase()}`}>
      <div className="loyalty-top">
        <span className="loyalty-name">{cardLabels[loyalty.card] ?? loyalty.card}</span>
        <span className="loyalty-brand">Смакота</span>
      </div>
      <div className="loyalty-balance">
        <span>{loyalty.bonusBalance.toFixed(0)}</span>
        <small>бонусів · 1 бонус = 1 ₴</small>
      </div>
      <ul className="loyalty-perks">
        <li>+{Math.round(loyalty.accrualRate * 100)}% бонусами з кожного замовлення</li>
        {loyalty.regularDiscountRate > 0 && <li>Знижка {Math.round(loyalty.regularDiscountRate * 100)}% на всі замовлення</li>}
        {loyalty.freeDelivery && <li>Безкоштовна доставка</li>}
      </ul>
      {loyalty.nextCard && (
        <div className="loyalty-progress">
          <div className="bar"><span style={{ width: `${progress}%` }} /></div>
          <small>
            До картки «{cardLabels[loyalty.nextCard]}»: {loyalty.ordersToNextCard} {plural(loyalty.ordersToNextCard ?? 0, 'замовлення', 'замовлення', 'замовлень')}
            {loyalty.spentToNextCard !== null && ` або ще ${formatMoney(loyalty.spentToNextCard)}`}
          </small>
        </div>
      )}
    </div>
  )
}

export function CabinetOverviewPage() {
  const { data, error, reload } = useAsync(() => cabinetApi.overview(), [])
  if (error) return <ErrorState message={error.message} onRetry={reload} />
  if (!data) return <Spinner />

  return (
    <div className="overview">
      <div className="overview-top">
        <LoyaltyCard loyalty={data.loyalty} />
        <div className="stats">
          <div className="stat card"><strong>{data.totalOrders}</strong><span>усього замовлень</span></div>
          <div className="stat card"><strong>{data.loyalty.deliveredOrders}</strong><span>виконано</span></div>
          <div className="stat card"><strong>{formatMoney(data.loyalty.totalSpent)}</strong><span>витрачено</span></div>
          <Link to="/cabinet/favorites" className="stat card"><strong>{data.favoritesCount}</strong><span>улюблених закладів</span></Link>
          <Link to="/notifications" className="stat card"><strong>{data.unreadNotifications}</strong><span>нових сповіщень</span></Link>
        </div>
      </div>

      {data.activeOrders.length > 0 && (
        <section>
          <h2>Активні замовлення</h2>
          <div className="card list-card">{data.activeOrders.map(o => <OrderRow key={o.id} order={o} />)}</div>
        </section>
      )}

      <section>
        <div className="section-head">
          <h2>Останні замовлення</h2>
          <Link to="/orders">Усі →</Link>
        </div>
        {data.recentOrders.length === 0
          ? <EmptyState icon="🧾" title="Ще немає замовлень"><Link to="/" className="btn btn-primary">Обрати заклад</Link></EmptyState>
          : <div className="card list-card">{data.recentOrders.map(o => <OrderRow key={o.id} order={o} />)}</div>}
      </section>
    </div>
  )
}

export function ProfilePage() {
  const { user, setUser } = useAuth()
  const toast = useToast()
  const [fullName, setFullName] = useState(user?.fullName ?? '')
  const [phone, setPhone] = useState(user?.phone ?? '')
  const [passwords, setPasswords] = useState({ current: '', next: '', confirm: '' })
  const [busy, setBusy] = useState(false)

  const saveProfile = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    try {
      setUser(await profileApi.update(fullName.trim(), phone.trim() || null))
      toast.success('Профіль збережено.')
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  const changePassword = async (e: FormEvent) => {
    e.preventDefault()
    if (passwords.next.length < 8) return toast.error('Новий пароль має містити щонайменше 8 символів.')
    if (passwords.next !== passwords.confirm) return toast.error('Паролі не збігаються.')
    setBusy(true)
    try {
      await profileApi.changePassword(passwords.current, passwords.next)
      setPasswords({ current: '', next: '', confirm: '' })
      toast.success('Пароль змінено.')
    } catch (err) {
      toast.error(errorMessage(err, 'Не вдалося змінити пароль.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="grid-2 align-start">
      <form className="card form" onSubmit={saveProfile}>
        <h3>Особисті дані</h3>
        <label className="field"><span>Email</span><input value={user?.email ?? ''} disabled /></label>
        <label className="field"><span>Імʼя та прізвище</span><input required minLength={2} value={fullName} onChange={e => setFullName(e.target.value)} /></label>
        <label className="field"><span>Телефон</span><input type="tel" value={phone} onChange={e => setPhone(e.target.value)} placeholder="+380…" /></label>
        <button className="btn btn-primary" disabled={busy}>Зберегти</button>
      </form>
      <form className="card form" onSubmit={changePassword}>
        <h3>Зміна пароля</h3>
        <label className="field"><span>Поточний пароль</span><input type="password" autoComplete="current-password" required value={passwords.current} onChange={e => setPasswords(p => ({ ...p, current: e.target.value }))} /></label>
        <label className="field"><span>Новий пароль</span><input type="password" autoComplete="new-password" required value={passwords.next} onChange={e => setPasswords(p => ({ ...p, next: e.target.value }))} /></label>
        <label className="field"><span>Повторіть новий пароль</span><input type="password" autoComplete="new-password" required value={passwords.confirm} onChange={e => setPasswords(p => ({ ...p, confirm: e.target.value }))} /></label>
        <button className="btn" disabled={busy}>Змінити пароль</button>
      </form>
    </div>
  )
}

const LVIV_CENTER = { latitude: 49.8419, longitude: 24.0315 }
const emptyAddress: AddressRequest = { label: 'Дім', street: '', city: 'Львів', ...LVIV_CENTER, isDefault: false }

function AddressForm({ initial, onClose, onSaved }: { initial: Address | null; onClose: () => void; onSaved: () => void }) {
  const toast = useToast()
  const [form, setForm] = useState<AddressRequest>(initial ?? emptyAddress)
  const [busy, setBusy] = useState(false)
  const [locating, setLocating] = useState(false)

  const set = <K extends keyof AddressRequest>(key: K, value: AddressRequest[K]) => setForm(f => ({ ...f, [key]: value }))

  const locate = () => {
    if (!navigator.geolocation) return toast.error('Браузер не підтримує геолокацію.')
    setLocating(true)
    navigator.geolocation.getCurrentPosition(
      pos => {
        setForm(f => ({ ...f, latitude: Number(pos.coords.latitude.toFixed(6)), longitude: Number(pos.coords.longitude.toFixed(6)) }))
        setLocating(false)
      },
      () => {
        toast.error('Не вдалося визначити місцезнаходження.')
        setLocating(false)
      },
      { timeout: 10000 }
    )
  }

  const save = async () => {
    setBusy(true)
    try {
      const data = { ...form, label: form.label.trim(), street: form.street.trim(), city: form.city.trim() }
      if (initial) await profileApi.updateAddress(initial.id, data)
      else await profileApi.addAddress(data)
      toast.success('Адресу збережено.')
      onSaved()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      title={initial ? 'Редагувати адресу' : 'Нова адреса'}
      onClose={onClose}
      footer={
        <>
          <button className="btn btn-ghost" onClick={onClose}>Скасувати</button>
          <button className="btn btn-primary" disabled={busy || !form.street.trim() || !form.label.trim()} onClick={() => void save()}>Зберегти</button>
        </>
      }
    >
      <div className="grid-2">
        <label className="field"><span>Назва</span><input value={form.label} maxLength={64} onChange={e => set('label', e.target.value)} placeholder="Дім, Робота…" /></label>
        <label className="field"><span>Місто</span><input value={form.city} maxLength={128} onChange={e => set('city', e.target.value)} /></label>
      </div>
      <label className="field"><span>Вулиця, будинок, квартира</span><input value={form.street} maxLength={256} onChange={e => set('street', e.target.value)} placeholder="вул. Городоцька, 15, кв. 4" /></label>
      <div className="grid-2">
        <label className="field"><span>Широта</span><input type="number" step="0.000001" value={form.latitude} onChange={e => set('latitude', Number(e.target.value))} /></label>
        <label className="field"><span>Довгота</span><input type="number" step="0.000001" value={form.longitude} onChange={e => set('longitude', Number(e.target.value))} /></label>
      </div>
      <button className="btn btn-ghost btn-sm" onClick={locate} disabled={locating}>{locating ? 'Визначаємо…' : '📍 Моє місцезнаходження'}</button>
      <p className="muted small">Координати потрібні, щоб розрахувати відстань і вартість доставки (зона доставки — до 15 км від закладу).</p>
      <label className="check">
        <input type="checkbox" checked={form.isDefault} onChange={e => set('isDefault', e.target.checked)} />
        <span>Адреса за замовчуванням</span>
      </label>
    </Modal>
  )
}

export function AddressesPage() {
  const toast = useToast()
  const { data, error, reload } = useAsync(() => profileApi.addresses(), [])
  const [editing, setEditing] = useState<Address | null | undefined>(undefined)

  const remove = async (address: Address) => {
    try {
      await profileApi.deleteAddress(address.id)
      toast.show(`Адресу «${address.label}» видалено.`)
      await reload()
    } catch (e) {
      toast.error(errorMessage(e))
    }
  }

  const makeDefault = async (address: Address) => {
    try {
      await profileApi.updateAddress(address.id, { ...address, isDefault: true })
      await reload()
    } catch (e) {
      toast.error(errorMessage(e))
    }
  }

  if (error) return <ErrorState message={error.message} onRetry={reload} />
  if (!data) return <Spinner />

  return (
    <div>
      <div className="section-head">
        <p className="muted">Збережені адреси для швидкого оформлення.</p>
        <button className="btn btn-primary" onClick={() => setEditing(null)}>+ Додати адресу</button>
      </div>
      {data.length === 0 ? <EmptyState icon="📍" title="Ще немає адрес"><p>Додайте адресу, щоб замовляти доставку.</p></EmptyState> : (
        <div className="address-grid">
          {data.map(a => (
            <div key={a.id} className={`card address-card ${a.isDefault ? 'is-default' : ''}`}>
              <div className="section-head">
                <strong>{a.label}</strong>
                {a.isDefault && <span className="badge">основна</span>}
              </div>
              <p>{a.street}, {a.city}</p>
              <p className="muted small">{a.latitude.toFixed(4)}, {a.longitude.toFixed(4)}</p>
              <div className="row-actions">
                <button className="btn btn-ghost btn-sm" onClick={() => setEditing(a)}>Редагувати</button>
                {!a.isDefault && <button className="btn btn-ghost btn-sm" onClick={() => void makeDefault(a)}>Зробити основною</button>}
                <button className="btn btn-ghost btn-sm danger" onClick={() => void remove(a)}>Видалити</button>
              </div>
            </div>
          ))}
        </div>
      )}
      {editing !== undefined && <AddressForm initial={editing} onClose={() => setEditing(undefined)} onSaved={() => { setEditing(undefined); void reload() }} />}
    </div>
  )
}

export function LoyaltyPage() {
  const [page, setPage] = useState(1)
  const summary = useAsync(() => loyaltyApi.summary(), [])
  const transactions = useAsync(() => loyaltyApi.transactions(page), [page])

  if (summary.error) return <ErrorState message={summary.error.message} onRetry={summary.reload} />
  if (!summary.data) return <Spinner />

  return (
    <div className="grid-2 align-start">
      <div className="stack">
        <LoyaltyCard loyalty={summary.data} />
        <div className="card">
          <h3>Як це працює</h3>
          <ul className="perks-list">
            <li><strong>Стандартна</strong> — 3% бонусами з кожного виконаного замовлення.</li>
            <li><strong>Постійний клієнт</strong> — після 5 замовлень: знижка 5% і 5% бонусами.</li>
            <li><strong>Преміум</strong> — після 15 замовлень або 10 000 ₴: безкоштовна доставка і 7% бонусами.</li>
            <li>Бонусами можна оплатити до 50% замовлення.</li>
          </ul>
        </div>
      </div>
      <div className="card">
        <h3>Історія бонусів</h3>
        {!transactions.data ? <Spinner /> : transactions.data.items.length === 0 ? <p className="muted">Поки що порожньо.</p> : (
          <>
            <ul className="tx-list">
              {transactions.data.items.map(t => (
                <li key={t.id}>
                  <div>
                    <strong>{transactionLabels[t.type]}</strong>
                    <span className="muted small">{formatDateTime(t.createdAt)}{t.orderId && <> · <Link to={`/orders/${t.orderId}`}>замовлення</Link></>}</span>
                  </div>
                  <strong className={t.type === 'Redemption' ? 'minus' : 'plus'}>{t.type === 'Redemption' ? '−' : '+'}{t.amount.toFixed(0)}</strong>
                </li>
              ))}
            </ul>
            <Pagination page={transactions.data.page} totalPages={transactions.data.totalPages} onChange={setPage} />
          </>
        )}
      </div>
    </div>
  )
}

export function FavoritesPage() {
  const toast = useToast()
  const { data, error, reload, setData } = useAsync(() => favoritesApi.list(), [])

  const remove = async (id: string, name: string) => {
    setData(list => list?.filter(r => r.id !== id))
    try {
      await favoritesApi.remove(id)
      toast.show(`«${name}» прибрано з улюблених`)
    } catch (e) {
      toast.error(errorMessage(e))
      void reload()
    }
  }

  if (error) return <ErrorState message={error.message} onRetry={reload} />
  if (!data) return <Spinner />
  if (data.length === 0) {
    return (
      <EmptyState icon="♡" title="Тут поки порожньо">
        <p>Натисніть ♡ на картці закладу, щоб зберегти його сюди.</p>
        <Link to="/" className="btn btn-primary">До каталогу</Link>
      </EmptyState>
    )
  }

  return (
    <div className="restaurant-grid">
      {data.map(r => <RestaurantCard key={r.id} restaurant={r} favorite onToggleFavorite={x => void remove(x.id, x.name)} />)}
    </div>
  )
}
