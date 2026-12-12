import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { MapContainer, Marker, TileLayer, Tooltip } from 'react-leaflet'
import { adminApi } from '../../api/adminEndpoints'
import type { Courier } from '../../api/adminTypes'
import type { OrderStatus } from '../../api/types'
import { BarChart } from '../../components/BarChart'
import { LVIV_CENTER, courierIcon } from '../../components/maps'
import { ErrorState, Spinner } from '../../components/ui'
import { formatMoney, statusLabels } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'
import { useCourierLocations } from '../../notifications/NotificationsContext'
import { formatValue, vehicleLabels } from './adminFormat'

const activeStatuses: OrderStatus[] = ['Created', 'Accepted', 'Preparing', 'Delivering']

export function CouriersMap({ couriers, height = 320 }: { couriers: Courier[]; height?: number }) {
  const positioned = couriers.filter(c => c.latitude !== null && c.longitude !== null)
  return (
    <MapContainer className="map" style={{ height }} center={LVIV_CENTER} zoom={13} scrollWheelZoom={false}>
      <TileLayer url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png" attribution="&copy; OpenStreetMap" />
      {positioned.map(c => (
        <Marker key={c.id} position={[c.latitude!, c.longitude!]} icon={courierIcon(c.vehicle)} opacity={c.activeOrderId || !c.isAvailable ? 1 : 0.75}>
          <Tooltip direction="top">
            <strong>{c.fullName}</strong><br />
            {vehicleLabels[c.vehicle]} · {c.activeOrderId ? 'везе замовлення' : c.isAvailable ? 'вільний' : 'не на зміні'}
          </Tooltip>
        </Marker>
      ))}
    </MapContainer>
  )
}

export function useLiveCouriers(refreshMs = 15000) {
  const couriers = useAsync(() => adminApi.couriers(), [])
  useEffect(() => {
    const timer = window.setInterval(() => void couriers.reload(), refreshMs)
    return () => window.clearInterval(timer)
  }, [couriers.reload, refreshMs])

  useCourierLocations(location => {
    couriers.setData(list => list?.map(c => (c.id === location.courierId
      ? { ...c, latitude: location.latitude, longitude: location.longitude, activeOrderId: location.progress >= 1 ? null : location.orderId }
      : c)))
  })

  return couriers
}

export function DashboardPage() {
  const dashboard = useAsync(() => adminApi.dashboard(), [])
  const metrics = useAsync(() => adminApi.liveMetrics(), [])
  const couriers = useLiveCouriers()
  const [, setTick] = useState(0)

  useEffect(() => {
    const timer = window.setInterval(() => {
      void dashboard.reload()
      void metrics.reload()
      setTick(t => t + 1)
    }, 20000)
    return () => window.clearInterval(timer)
  }, [dashboard.reload, metrics.reload])

  const week = useMemo(() => (dashboard.data?.lastWeek ?? []).map(p => ({ label: formatValue(p.date, 'date'), value: p.revenue })), [dashboard.data])

  if (dashboard.error) return <ErrorState message={dashboard.error.message} onRetry={dashboard.reload} />
  if (!dashboard.data) return <Spinner />
  const c = dashboard.data.counters
  const activeTotal = activeStatuses.reduce((sum, s) => sum + (c.activeByStatus[s] ?? 0), 0)

  return (
    <div className="admin-page">
      <div className="admin-head">
        <h1>Дашборд</h1>
        <span className="muted">Оновлюється автоматично</span>
      </div>

      <div className="kpis">
        <div className="kpi card"><span>Виторг сьогодні</span><strong>{formatMoney(c.revenueToday)}</strong><small>{c.deliveredToday} виконано</small></div>
        <div className="kpi card"><span>Замовлень сьогодні</span><strong>{c.ordersToday}</strong><small>{c.cancelledToday} скасовано</small></div>
        <Link to="/admin/orders" className="kpi card accent"><span>Активних зараз</span><strong>{activeTotal}</strong><small>{dashboard.data.liveDeliveries} в дорозі</small></Link>
        <Link to="/admin/couriers" className="kpi card"><span>Кур’єри</span><strong>{c.couriersAvailable} / {c.couriersTotal}</strong><small>вільних</small></Link>
        <Link to="/admin/users" className="kpi card"><span>Клієнти</span><strong>{c.customersTotal}</strong><small>+{c.newCustomersToday} сьогодні</small></Link>
        <Link to="/admin/restaurants" className="kpi card"><span>Заклади</span><strong>{c.restaurantsActive}</strong><small>середній рейтинг {c.averageRating > 0 ? c.averageRating.toFixed(2) : '—'}</small></Link>
      </div>

      <div className="admin-grid">
        <section className="card">
          <div className="section-head"><h3>Виторг за 7 днів</h3><Link to="/admin/reports">Звіти →</Link></div>
          <BarChart data={week} format={v => formatMoney(v)} />
        </section>
        <section className="card">
          <h3>Активні замовлення</h3>
          <ul className="status-list">
            {activeStatuses.map(s => (
              <li key={s}>
                <Link to={`/admin/orders?status=${s}`}>
                  <span className={`badge status-${s.toLowerCase()}`}>{statusLabels[s]}</span>
                  <strong>{c.activeByStatus[s] ?? 0}</strong>
                </Link>
              </li>
            ))}
          </ul>
          {metrics.data && (
            <p className="muted small">
              З моменту запуску сервера: {Object.entries(metrics.data.transitionsByStatus).map(([k, v]) => `${statusLabels[k as OrderStatus] ?? k} ${v}`).join(' · ') || 'подій ще не було'}
            </p>
          )}
        </section>
      </div>

      <section className="card">
        <div className="section-head"><h3>Кур’єри на карті</h3><Link to="/admin/couriers">Усі кур’єри →</Link></div>
        {couriers.data ? <CouriersMap couriers={couriers.data} /> : <Spinner />}
      </section>
    </div>
  )
}
