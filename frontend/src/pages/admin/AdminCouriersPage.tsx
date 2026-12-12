import { useState } from 'react'
import { Link } from 'react-router-dom'
import { adminApi } from '../../api/adminEndpoints'
import type { Courier, VehicleType } from '../../api/adminTypes'
import { LocationPicker, LVIV_CENTER } from '../../components/maps'
import { useToast } from '../../components/Toasts'
import { EmptyState, ErrorState, Modal, Spinner } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { shortId } from '../../lib/format'
import { CouriersMap, useLiveCouriers } from './DashboardPage'
import { vehicleEmoji, vehicleLabels } from './adminFormat'

const vehicles: VehicleType[] = ['Bicycle', 'Scooter', 'Car']

function CourierForm({ courier, onClose, onSaved }: { courier: Courier | null; onClose: () => void; onSaved: () => void }) {
  const toast = useToast()
  const [form, setForm] = useState({
    fullName: courier?.fullName ?? '',
    phone: courier?.phone ?? '',
    email: '',
    password: '',
    vehicle: courier?.vehicle ?? ('Bicycle' as VehicleType),
    isAvailable: courier?.isAvailable ?? true,
    latitude: LVIV_CENTER[0],
    longitude: LVIV_CENTER[1]
  })
  const [busy, setBusy] = useState(false)

  const save = async () => {
    setBusy(true)
    try {
      if (courier) {
        await adminApi.updateCourier(courier.id, { fullName: form.fullName.trim(), phone: form.phone.trim() || null, vehicle: form.vehicle, isAvailable: form.isAvailable })
      } else {
        await adminApi.createCourier({
          fullName: form.fullName.trim(),
          phone: form.phone.trim() || null,
          email: form.email.trim(),
          password: form.password,
          vehicle: form.vehicle,
          latitude: form.latitude,
          longitude: form.longitude
        })
      }
      toast.success('Кур’єра збережено.')
      onSaved()
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal title={courier ? 'Редагувати кур’єра' : 'Новий кур’єр'} onClose={onClose} footer={
      <>
        <button className="btn btn-ghost" onClick={onClose}>Скасувати</button>
        <button className="btn btn-primary" disabled={busy || form.fullName.trim().length < 2 || (!courier && (!form.email || form.password.length < 8))} onClick={() => void save()}>Зберегти</button>
      </>
    }>
      <div className="grid-2">
        <label className="field"><span>Імʼя та прізвище</span><input value={form.fullName} onChange={e => setForm(f => ({ ...f, fullName: e.target.value }))} /></label>
        <label className="field"><span>Телефон</span><input value={form.phone} onChange={e => setForm(f => ({ ...f, phone: e.target.value }))} placeholder="+380…" /></label>
      </div>
      {!courier && (
        <div className="grid-2">
          <label className="field"><span>Email для входу</span><input type="email" value={form.email} onChange={e => setForm(f => ({ ...f, email: e.target.value }))} /></label>
          <label className="field"><span>Пароль (від 8 символів)</span><input type="password" autoComplete="new-password" value={form.password} onChange={e => setForm(f => ({ ...f, password: e.target.value }))} /></label>
        </div>
      )}
      <div className="field">
        <span>Транспорт</span>
        <div className="option-grid">
          {vehicles.map(v => (
            <label key={v} className={`option ${form.vehicle === v ? 'active' : ''}`}>
              <input type="radio" checked={form.vehicle === v} onChange={() => setForm(f => ({ ...f, vehicle: v }))} />
              <strong>{vehicleEmoji[v]} {vehicleLabels[v]}</strong>
            </label>
          ))}
        </div>
      </div>
      {courier ? (
        <label className="check">
          <input type="checkbox" checked={form.isAvailable} disabled={!!courier.activeOrderId} onChange={e => setForm(f => ({ ...f, isAvailable: e.target.checked }))} />
          <span>На зміні (може отримувати замовлення){courier.activeOrderId && ' — зараз у дорозі'}</span>
        </label>
      ) : (
        <div className="field">
          <span>Початкова позиція</span>
          <LocationPicker value={form} onChange={p => setForm(f => ({ ...f, ...p }))} />
        </div>
      )}
    </Modal>
  )
}

export function AdminCouriersPage() {
  const couriers = useLiveCouriers(10000)
  const [editing, setEditing] = useState<Courier | null | undefined>(undefined)

  if (couriers.error) return <ErrorState message={couriers.error.message} onRetry={couriers.reload} />

  return (
    <div className="admin-page">
      <div className="admin-head">
        <h1>Кур’єри</h1>
        <button className="btn btn-primary" onClick={() => setEditing(null)}>+ Додати кур’єра</button>
      </div>
      {!couriers.data ? <Spinner /> : couriers.data.length === 0 ? <EmptyState icon="🛵" title="Кур’єрів ще немає" /> : (
        <>
          <section className="card"><CouriersMap couriers={couriers.data} height={300} /></section>
          <div className="card table-card">
            <table className="table">
              <thead><tr><th>Кур’єр</th><th>Транспорт</th><th>Телефон</th><th>Стан</th><th className="num">Доставок</th><th /></tr></thead>
              <tbody>
                {couriers.data.map(c => (
                  <tr key={c.id}>
                    <td><strong>{c.fullName}</strong><br /><span className="muted small">{c.email}</span></td>
                    <td>{vehicleEmoji[c.vehicle]} {vehicleLabels[c.vehicle]}</td>
                    <td>{c.phone ?? '—'}</td>
                    <td>
                      {c.activeOrderId
                        ? <Link className="badge status-delivering" to={`/admin/orders?id=${c.activeOrderId}`}>везе №{shortId(c.activeOrderId)}</Link>
                        : c.isAvailable ? <span className="badge status-delivered">вільний</span> : <span className="badge">не на зміні</span>}
                    </td>
                    <td className="num">{c.deliveredOrders}</td>
                    <td className="num"><button className="btn btn-ghost btn-sm" onClick={() => setEditing(c)}>Редагувати</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
      {editing !== undefined && <CourierForm courier={editing} onClose={() => setEditing(undefined)} onSaved={() => { setEditing(undefined); void couriers.reload() }} />}
    </div>
  )
}
