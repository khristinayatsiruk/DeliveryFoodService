import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { adminApi } from '../../api/adminEndpoints'
import type { AdminUser, LoyaltyCard, UserRole } from '../../api/adminTypes'
import { useToast } from '../../components/Toasts'
import { EmptyState, ErrorState, Modal, Pagination, Spinner } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { cardLabels, formatDateTime, formatMoney } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'
import { roleLabels } from './adminFormat'

const cards: LoyaltyCard[] = ['Standard', 'Regular', 'Premium']
const roles: UserRole[] = ['Customer', 'Courier', 'Admin']

function LoyaltyDialog({ user, onClose, onSaved }: { user: AdminUser; onClose: () => void; onSaved: (u: AdminUser) => void }) {
  const toast = useToast()
  const [card, setCard] = useState<LoyaltyCard>(user.loyaltyCard)
  const [amount, setAmount] = useState('')
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const value = Number(amount.replace(',', '.'))

  const run = async (action: () => Promise<AdminUser>, message: string) => {
    setBusy(true)
    try {
      const updated = await action()
      toast.success(message)
      onSaved(updated)
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={`Лояльність: ${user.fullName}`} onClose={onClose}>
      <div className="loyalty-admin">
        <div className="stat-row">
          <div><span className="muted small">Картка</span><strong>{cardLabels[user.loyaltyCard]}</strong></div>
          <div><span className="muted small">Бонуси</span><strong>{user.bonusBalance.toFixed(0)}</strong></div>
          <div><span className="muted small">Виконано замовлень</span><strong>{user.deliveredOrders}</strong></div>
          <div><span className="muted small">Витрачено</span><strong>{formatMoney(user.totalSpent)}</strong></div>
        </div>

        <h4>Змінити картку</h4>
        <div className="option-grid">
          {cards.map(c => (
            <label key={c} className={`option card-${c.toLowerCase()} ${card === c ? 'active' : ''}`}>
              <input type="radio" checked={card === c} onChange={() => setCard(c)} />
              <strong>{cardLabels[c]}</strong>
            </label>
          ))}
        </div>
        <button className="btn" disabled={busy || card === user.loyaltyCard} onClick={() => void run(() => adminApi.setLoyaltyCard(user.id, card), 'Картку змінено.')}>Застосувати картку</button>

        <h4>Нарахувати або списати бонуси</h4>
        <div className="grid-2">
          <label className="field"><span>Кількість (мінус — списання)</span><input inputMode="decimal" value={amount} onChange={e => setAmount(e.target.value)} placeholder="напр. 50 або -20" /></label>
          <label className="field"><span>Причина</span><input value={reason} onChange={e => setReason(e.target.value)} placeholder="Компенсація за затримку" maxLength={200} /></label>
        </div>
        <button className="btn btn-primary" disabled={busy || !value || Number.isNaN(value) || reason.trim().length < 3}
          onClick={() => void run(() => adminApi.adjustBonus(user.id, value, reason.trim()), value > 0 ? 'Бонуси нараховано.' : 'Бонуси списано.')}>
          {value < 0 ? 'Списати' : 'Нарахувати'}
        </button>
        <p className="muted small">Клієнт отримає сповіщення про зміну.</p>
      </div>
    </Modal>
  )
}

export function AdminUsersPage() {
  const [params, setParams] = useSearchParams()
  const page = Number(params.get('page') ?? 1)
  const role = (params.get('role') as UserRole | null) ?? 'Customer'
  const loyaltyCard = (params.get('card') as LoyaltyCard | null) ?? undefined
  const search = params.get('q') ?? ''
  const [input, setInput] = useState(search)
  const [editing, setEditing] = useState<AdminUser | null>(null)
  const users = useAsync(() => adminApi.users({ page, role, loyaltyCard, search: search || undefined, pageSize: 20 }), [page, role, loyaltyCard, search])

  const set = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params)
    Object.entries(changes).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    next.delete('page')
    if (changes.page) next.set('page', changes.page)
    setParams(next, { replace: true })
  }

  return (
    <div className="admin-page">
      <div className="admin-head"><h1>Користувачі</h1></div>
      <div className="toolbar">
        <form onSubmit={e => { e.preventDefault(); set({ q: input.trim() || null }) }}>
          <input type="search" placeholder="Імʼя, email або телефон" value={input} onChange={e => setInput(e.target.value)} />
          <button className="btn">Знайти</button>
        </form>
        <select value={role} onChange={e => set({ role: e.target.value, card: null })}>
          {roles.map(r => <option key={r} value={r}>{roleLabels[r]}и</option>)}
        </select>
        {role === 'Customer' && (
          <select value={loyaltyCard ?? ''} onChange={e => set({ card: e.target.value || null })}>
            <option value="">Усі картки</option>
            {cards.map(c => <option key={c} value={c}>{cardLabels[c]}</option>)}
          </select>
        )}
      </div>
      {users.error ? <ErrorState message={users.error.message} onRetry={users.reload} />
        : !users.data ? <Spinner />
        : users.data.items.length === 0 ? <EmptyState icon="👥" title="Нікого не знайдено" />
        : (
          <div className="card table-card">
            <table className="table">
              <thead>
                <tr><th>Користувач</th><th>Телефон</th><th>Зареєстровано</th>{role === 'Customer' && <><th>Картка</th><th className="num">Бонуси</th><th className="num">Замовлень</th><th className="num">Витрачено</th><th /></>}</tr>
              </thead>
              <tbody>
                {users.data.items.map(u => (
                  <tr key={u.id}>
                    <td><strong>{u.fullName}</strong><br /><span className="muted small">{u.email}</span></td>
                    <td>{u.phone ?? '—'}</td>
                    <td>{formatDateTime(u.createdAt)}</td>
                    {role === 'Customer' && (
                      <>
                        <td><span className={`badge card-${u.loyaltyCard.toLowerCase()}`}>{cardLabels[u.loyaltyCard]}</span></td>
                        <td className="num">{u.bonusBalance.toFixed(0)}</td>
                        <td className="num">{u.deliveredOrders} / {u.ordersCount}</td>
                        <td className="num">{formatMoney(u.totalSpent)}</td>
                        <td className="num"><button className="btn btn-sm btn-ghost" onClick={() => setEditing(u)}>Лояльність</button></td>
                      </>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
            <Pagination page={users.data.page} totalPages={users.data.totalPages} onChange={p => set({ page: String(p) })} />
          </div>
        )}
      {editing && (
        <LoyaltyDialog user={editing} onClose={() => setEditing(null)} onSaved={u => {
          setEditing(u)
          users.setData(d => d && { ...d, items: d.items.map(x => (x.id === u.id ? u : x)) })
        }} />
      )}
    </div>
  )
}
