import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { HubConnectionBuilder, HubConnectionState, LogLevel, type HubConnection } from '@microsoft/signalr'
import { notificationsApi } from '../api/endpoints'
import type { CourierLocationPush, Notification, OrderStatusPush } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toasts'

type OrderListener = (update: OrderStatusPush) => void
type LocationListener = (location: CourierLocationPush) => void

interface NotificationsState {
  unread: number
  live: boolean
  latest: Notification[]
  refreshUnread: () => Promise<void>
  setUnread: (count: number) => void
  subscribeOrders: (listener: OrderListener) => () => void
  subscribeLocations: (listener: LocationListener) => () => void
}

const NotificationsContext = createContext<NotificationsState | null>(null)

const titles: Record<Notification['type'], string> = {
  OrderStatus: 'Статус замовлення',
  Bonus: 'Бонуси',
  Promotion: 'Акція'
}

export function NotificationsProvider({ children }: { children: ReactNode }) {
  const { token, isCustomer, user } = useAuth()
  const isAdmin = user?.role === 'Admin'
  const toast = useToast()
  const [unread, setUnread] = useState(0)
  const [live, setLive] = useState(false)
  const [latest, setLatest] = useState<Notification[]>([])
  const listeners = useRef(new Set<OrderListener>())
  const locationListeners = useRef(new Set<LocationListener>())

  const refreshUnread = useCallback(async () => {
    if (!token) return
    try {
      setUnread(await notificationsApi.unreadCount())
    } catch {
      setUnread(0)
    }
  }, [token])

  useEffect(() => {
    if (!token || !(isCustomer || isAdmin)) {
      setUnread(0)
      setLatest([])
      return
    }

    if (isCustomer) void refreshUnread()

    const connection: HubConnection = new HubConnectionBuilder()
      .withUrl('/hubs/notifications', { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('notification', (n: Notification) => {
      setUnread(count => count + 1)
      setLatest(list => [n, ...list].slice(0, 20))
      toast.show(n.message, n.type === 'Promotion' ? 'success' : 'info', titles[n.type])
    })
    connection.on('orderStatus', (update: OrderStatusPush) => {
      listeners.current.forEach(listener => listener(update))
    })
    connection.on('courierLocation', (location: CourierLocationPush) => {
      locationListeners.current.forEach(listener => listener(location))
    })
    connection.onreconnecting(() => setLive(false))
    connection.onreconnected(() => {
      setLive(true)
      if (isCustomer) void refreshUnread()
    })
    connection.onclose(() => setLive(false))

    let disposed = false
    connection.start()
      .then(() => !disposed && setLive(true))
      .catch(() => setLive(false))

    return () => {
      disposed = true
      setLive(false)
      if (connection.state !== HubConnectionState.Disconnected) void connection.stop()
    }
  }, [token, isCustomer, isAdmin, refreshUnread, toast])

  const subscribeOrders = useCallback((listener: OrderListener) => {
    listeners.current.add(listener)
    return () => {
      listeners.current.delete(listener)
    }
  }, [])

  const subscribeLocations = useCallback((listener: LocationListener) => {
    locationListeners.current.add(listener)
    return () => {
      locationListeners.current.delete(listener)
    }
  }, [])

  const value = useMemo<NotificationsState>(() => ({
    unread,
    live,
    latest,
    refreshUnread,
    setUnread,
    subscribeOrders,
    subscribeLocations
  }), [unread, live, latest, refreshUnread, subscribeOrders, subscribeLocations])

  return <NotificationsContext.Provider value={value}>{children}</NotificationsContext.Provider>
}

export function useNotifications() {
  const ctx = useContext(NotificationsContext)
  if (!ctx) throw new Error('NotificationsProvider is missing')
  return ctx
}

export function useOrderUpdates(listener: OrderListener) {
  const { subscribeOrders } = useNotifications()
  const ref = useRef(listener)
  ref.current = listener
  useEffect(() => subscribeOrders(update => ref.current(update)), [subscribeOrders])
}

export function useCourierLocations(listener: LocationListener) {
  const { subscribeLocations } = useNotifications()
  const ref = useRef(listener)
  ref.current = listener
  useEffect(() => subscribeLocations(location => ref.current(location)), [subscribeLocations])
}
