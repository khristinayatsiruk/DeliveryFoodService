import type { DeliveryType, OrderStatus } from './types'

export type VehicleType = 'Bicycle' | 'Scooter' | 'Car'
export type LoyaltyCard = 'Standard' | 'Regular' | 'Premium'
export type UserRole = 'Customer' | 'Admin' | 'Courier'
export type OrderAction = 'Accept' | 'StartPreparing' | 'MarkDelivered' | 'Cancel'

export interface DashboardCounters {
  ordersToday: number
  revenueToday: number
  deliveredToday: number
  cancelledToday: number
  activeByStatus: Partial<Record<OrderStatus, number>>
  customersTotal: number
  newCustomersToday: number
  couriersTotal: number
  couriersAvailable: number
  restaurantsActive: number
  averageRating: number
}

export interface AdminDashboard {
  counters: DashboardCounters
  lastWeek: { date: string; orders: number; revenue: number }[]
  liveDeliveries: number
}

export interface LiveMetrics {
  since: string
  transitionsByStatus: Record<string, number>
  activeOrders: number
  deliveredRevenue: number
}

export interface Courier {
  id: string
  userId: string
  fullName: string
  email: string
  phone: string | null
  vehicle: VehicleType
  isAvailable: boolean
  latitude: number | null
  longitude: number | null
  activeOrderId: string | null
  deliveredOrders: number
}

export interface CreateCourierRequest {
  email: string
  password: string
  fullName: string
  phone: string | null
  vehicle: VehicleType
  latitude: number | null
  longitude: number | null
}

export interface UpdateCourierRequest {
  fullName: string
  phone: string | null
  vehicle: VehicleType
  isAvailable: boolean
}

export interface AdminUser {
  id: string
  email: string
  fullName: string
  phone: string | null
  role: UserRole
  loyaltyCard: LoyaltyCard
  bonusBalance: number
  createdAt: string
  ordersCount: number
  deliveredOrders: number
  totalSpent: number
  lastOrderAt: string | null
}

export interface AdminUserFilter {
  search?: string
  role?: UserRole
  loyaltyCard?: LoyaltyCard
  page?: number
  pageSize?: number
}

export interface ReportDescriptor {
  code: string
  title: string
  description: string
}

export type ReportValueType = 'text' | 'number' | 'money' | 'percent' | 'date' | 'rating'

export interface Report {
  code: string
  title: string
  description: string
  from: string
  to: string
  generatedAt: string
  columns: { key: string; title: string; type: ReportValueType }[]
  rows: Record<string, string | number | null>[]
  summary: { title: string; value: number; type: ReportValueType }[]
  chart: { title: string; labelKey: string; valueKey: string; valueType: ReportValueType } | null
}

export interface DeliveryTariff {
  deliveryType: DeliveryType
  baseFee: number
  perKmFee: number
  extraMinutes: number
}

export interface RestaurantRequest {
  name: string
  description: string | null
  cuisine: string
  address: string
  latitude: number
  longitude: number
  avgDeliveryMinutes: number
  minOrderAmount: number
  opensAt: string
  closesAt: string
  isActive: boolean
  imageUrl: string | null
}

export interface DishRequest {
  categoryId: string
  name: string
  description: string | null
  price: number
  weightGrams: number | null
  imageUrl: string | null
  isAvailable: boolean
}
