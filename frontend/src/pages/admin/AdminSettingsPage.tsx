import { useState } from 'react'
import { adminApi } from '../../api/adminEndpoints'
import type { DeliveryTariff } from '../../api/adminTypes'
import { useToast } from '../../components/Toasts'
import { ErrorState, Spinner } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { deliveryLabels } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'

function TariffRow({ tariff, onSaved }: { tariff: DeliveryTariff; onSaved: (t: DeliveryTariff) => void }) {
  const toast = useToast()
  const [form, setForm] = useState(tariff)
  const [busy, setBusy] = useState(false)
  const dirty = form.baseFee !== tariff.baseFee || form.perKmFee !== tariff.perKmFee || form.extraMinutes !== tariff.extraMinutes
  const pickup = tariff.deliveryType === 'Pickup'

  const save = async () => {
    setBusy(true)
    try {
      const saved = await adminApi.updateTariff(tariff.deliveryType, form.baseFee, form.perKmFee, form.extraMinutes)
      toast.success(`Тариф «${deliveryLabels[tariff.deliveryType]}» оновлено.`)
      onSaved(saved)
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setBusy(false)
    }
  }

  if (pickup) {
    return (
      <tr>
        <td><strong>{deliveryLabels[tariff.deliveryType]}</strong></td>
        <td colSpan={4} className="muted">завжди безкоштовно, тариф не налаштовується</td>
      </tr>
    )
  }

  return (
    <tr>
      <td><strong>{deliveryLabels[tariff.deliveryType]}</strong></td>
      <td><input type="number" min={0} step="1" value={form.baseFee} onChange={e => setForm(f => ({ ...f, baseFee: Number(e.target.value) }))} /></td>
      <td><input type="number" min={0} step="0.5" value={form.perKmFee} onChange={e => setForm(f => ({ ...f, perKmFee: Number(e.target.value) }))} /></td>
      <td><input type="number" min={-60} max={240} step="1" value={form.extraMinutes} onChange={e => setForm(f => ({ ...f, extraMinutes: Number(e.target.value) }))} /></td>
      <td className="num"><button className="btn btn-sm btn-primary" disabled={!dirty || busy} onClick={() => void save()}>Зберегти</button></td>
    </tr>
  )
}

export function AdminSettingsPage() {
  const toast = useToast()
  const tariffs = useAsync(() => adminApi.tariffs(), [])
  const [message, setMessage] = useState('')
  const [sending, setSending] = useState(false)

  const broadcast = async (e: React.FormEvent) => {
    e.preventDefault()
    setSending(true)
    try {
      const result = await adminApi.broadcast(message.trim())
      toast.success(`Надіслано ${result.recipients} клієнтам.`)
      setMessage('')
    } catch (err) {
      toast.error(errorMessage(err))
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="admin-page">
      <div className="admin-head"><h1>Тарифи й розсилки</h1></div>

      <section className="card">
        <h3>Тарифи доставки</h3>
        <p className="muted small">Вартість = базова ціна + ціна за км × відстань від закладу. Додаткові хвилини додаються до часу приготування.</p>
        {tariffs.error ? <ErrorState message={tariffs.error.message} onRetry={tariffs.reload} /> : !tariffs.data ? <Spinner /> : (
          <table className="table tariffs">
            <thead><tr><th>Спосіб</th><th>Базова ціна, ₴</th><th>За км, ₴</th><th>Додатково, хв</th><th /></tr></thead>
            <tbody>
              {tariffs.data.map(t => (
                <TariffRow key={t.deliveryType + t.baseFee + t.perKmFee + t.extraMinutes} tariff={t}
                  onSaved={saved => tariffs.setData(list => list?.map(x => (x.deliveryType === saved.deliveryType ? saved : x)))} />
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section className="card">
        <h3>Розсилка клієнтам</h3>
        <p className="muted small">Повідомлення з’явиться у сповіщеннях усіх клієнтів, а тим, хто зараз онлайн, — одразу спливаючим вікном.</p>
        <form className="form" onSubmit={e => void broadcast(e)}>
          <textarea rows={3} maxLength={500} value={message} onChange={e => setMessage(e.target.value)} placeholder="Сьогодні знижка 15% на всю піцу!" />
          <div className="form-actions">
            <span className="muted small">{message.length}/500</span>
            <button className="btn btn-primary" disabled={sending || message.trim().length < 3}>Надіслати всім</button>
          </div>
        </form>
      </section>
    </div>
  )
}
