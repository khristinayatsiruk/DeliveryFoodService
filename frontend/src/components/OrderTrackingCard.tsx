import { useState } from 'react'
import { ordersApi } from '../api/endpoints'
import type { OrderTracking } from '../api/types'
import { formatTime } from '../lib/format'
import { useAsync } from '../lib/useAsync'
import { useCourierLocations, useOrderUpdates } from '../notifications/NotificationsContext'
import { TrackingMap } from './maps'
import { Spinner } from './ui'

const vehicleLabels: Record<string, string> = { Bicycle: 'на велосипеді', Scooter: 'на скутері', Car: 'на авто' }

export function OrderTrackingCard({ orderId, loader = ordersApi.tracking }: { orderId: string; loader?: (id: string) => Promise<OrderTracking> }) {
  const { data, error, reload, setData } = useAsync(() => loader(orderId), [orderId])
  const [pulse, setPulse] = useState(0)

  useCourierLocations(location => {
    if (location.orderId !== orderId) return
    setData(current => current && ({
      ...current,
      isLive: true,
      progress: location.progress,
      remainingKm: location.remainingKm,
      estimatedArrivalAt: location.estimatedArrivalAt,
      courier: current.courier && { ...current.courier, latitude: location.latitude, longitude: location.longitude },
      traveled: [...current.traveled, { latitude: location.latitude, longitude: location.longitude }]
    } satisfies OrderTracking))
    setPulse(p => p + 1)
  })

  useOrderUpdates(update => {
    if (update.orderId === orderId) void reload()
  })

  const lastProgress = data?.progress ?? 0
  useCourierLocations(location => {
    if (location.orderId === orderId && location.progress >= 1 && lastProgress < 1) window.setTimeout(() => void reload(), 800)
  })

  if (error) return null
  if (!data) return <section className="card"><Spinner label="Завантажуємо карту…" /></section>

  const courier = data.courier && data.courier.latitude !== null && data.courier.longitude !== null
    ? { latitude: data.courier.latitude, longitude: data.courier.longitude, name: data.courier.fullName.split(' ')[0], vehicle: data.courier.vehicle }
    : null
  const delivered = data.status === 'Delivered'
  const percent = Math.round(data.progress * 100)

  return (
    <section className="card tracking-card">
      <div className="section-head">
        <h3>{delivered ? 'Маршрут доставки' : data.courier ? 'Кур’єр у дорозі' : 'Доставка'}</h3>
        {data.isLive && <span className="live-badge" key={pulse}>● наживо</span>}
      </div>
      <TrackingMap
        restaurant={data.restaurant}
        destination={data.destination}
        route={data.route}
        traveled={data.traveled}
        courier={delivered ? null : courier}
      />
      {data.courier && (
        <div className="tracking-info">
          <div>
            <strong>{data.courier.fullName}</strong>
            <span className="muted small"> {vehicleLabels[data.courier.vehicle] ?? ''}{data.courier.phone && ` · ${data.courier.phone}`}</span>
          </div>
          {!delivered && data.remainingKm !== null && (
            <div className="tracking-eta">
              <span>{data.remainingKm < 1 ? `${Math.round(data.remainingKm * 1000)} м` : `${data.remainingKm.toFixed(1)} км`}</span>
              {data.estimatedArrivalAt && <strong>прибуде ~{formatTime(data.estimatedArrivalAt)}</strong>}
            </div>
          )}
          {delivered && data.distanceKm !== null && <span className="muted small">Проїхав {data.distanceKm.toFixed(1)} км</span>}
        </div>
      )}
      {!delivered && data.courier && (
        <div className="progress"><span style={{ width: `${percent}%` }} /></div>
      )}
      {!data.courier && <p className="muted small">Щойно замовлення буде готове, ми передамо його кур’єру, і ви побачите його на карті.</p>}
    </section>
  )
}
