import { download, http } from './client'
import type {
  AdminDashboard,
  AdminUser,
  AdminUserFilter,
  Courier,
  CreateCourierRequest,
  DeliveryTariff,
  DishRequest,
  LiveMetrics,
  LoyaltyCard,
  OrderAction,
  Report,
  ReportDescriptor,
  RestaurantRequest,
  UpdateCourierRequest
} from './adminTypes'
import type {
  DeliveryType,
  Dish,
  MenuCategory,
  OrderDetails,
  OrderStatus,
  OrderSummary,
  OrderTracking,
  PagedResult,
  RestaurantDetails,
  RestaurantSummary
} from './types'

export const adminApi = {
  dashboard: () => http.get<AdminDashboard>('/api/admin/dashboard'),
  liveMetrics: () => http.get<LiveMetrics>('/api/admin/metrics/live'),
  broadcast: (message: string) => http.post<{ recipients: number }>('/api/admin/notifications/broadcast', { message }),

  orders: (filter: { status?: OrderStatus; restaurantId?: string; page?: number; pageSize?: number }) =>
    http.get<PagedResult<OrderSummary>>('/api/admin/orders', filter),
  order: (id: string) => http.get<OrderDetails>(`/api/admin/orders/${id}`),
  changeStatus: (id: string, action: OrderAction) => http.post<OrderDetails>(`/api/admin/orders/${id}/status`, { action }),
  dispatch: (id: string, courierId: string | null) => http.post<OrderDetails>(`/api/admin/orders/${id}/dispatch`, { courierId }),
  tracking: (id: string) => http.get<OrderTracking>(`/api/admin/orders/${id}/tracking`),

  couriers: () => http.get<Courier[]>('/api/admin/couriers'),
  createCourier: (data: CreateCourierRequest) => http.post<Courier>('/api/admin/couriers', data),
  updateCourier: (id: string, data: UpdateCourierRequest) => http.put<Courier>(`/api/admin/couriers/${id}`, data),

  restaurants: (page: number, search?: string) =>
    http.get<PagedResult<RestaurantSummary>>('/api/admin/restaurants', { page, pageSize: 50, search, includeInactive: true }),
  restaurant: (id: string) => http.get<RestaurantDetails>(`/api/admin/restaurants/${id}`),
  createRestaurant: (data: RestaurantRequest) => http.post<RestaurantDetails>('/api/admin/restaurants', data),
  updateRestaurant: (id: string, data: RestaurantRequest) => http.put<RestaurantDetails>(`/api/admin/restaurants/${id}`, data),
  deactivateRestaurant: (id: string) => http.del<void>(`/api/admin/restaurants/${id}`),
  createCategory: (restaurantId: string, name: string, sortOrder: number) =>
    http.post<MenuCategory>(`/api/admin/restaurants/${restaurantId}/categories`, { name, sortOrder }),
  updateCategory: (restaurantId: string, categoryId: string, name: string, sortOrder: number) =>
    http.put<MenuCategory>(`/api/admin/restaurants/${restaurantId}/categories/${categoryId}`, { name, sortOrder }),
  deleteCategory: (restaurantId: string, categoryId: string) =>
    http.del<void>(`/api/admin/restaurants/${restaurantId}/categories/${categoryId}`),
  createDish: (restaurantId: string, data: DishRequest) => http.post<Dish>(`/api/admin/restaurants/${restaurantId}/dishes`, data),
  updateDish: (id: string, data: DishRequest) => http.put<Dish>(`/api/admin/dishes/${id}`, data),
  setDishAvailability: (id: string, isAvailable: boolean) => http.patch<Dish>(`/api/admin/dishes/${id}/availability`, { isAvailable }),
  deleteDish: (id: string) => http.del<void>(`/api/admin/dishes/${id}`),

  users: (filter: AdminUserFilter) => http.get<PagedResult<AdminUser>>('/api/admin/users', { ...filter }),
  setLoyaltyCard: (id: string, card: LoyaltyCard) => http.put<AdminUser>(`/api/admin/users/${id}/loyalty-card`, { card }),
  adjustBonus: (id: string, amount: number, reason: string) => http.post<AdminUser>(`/api/admin/users/${id}/bonus`, { amount, reason }),

  reports: () => http.get<ReportDescriptor[]>('/api/admin/reports'),
  report: (code: string, from: string, to: string) => http.get<Report>(`/api/admin/reports/${code}`, { from, to }),
  exportReport: (code: string, from: string, to: string) => download(`/api/admin/reports/${code}/csv`, { from, to }),

  tariffs: () => http.get<DeliveryTariff[]>('/api/admin/delivery-tariffs'),
  updateTariff: (type: DeliveryType, baseFee: number, perKmFee: number, extraMinutes: number) =>
    http.put<DeliveryTariff>(`/api/admin/delivery-tariffs/${type}`, { baseFee, perKmFee, extraMinutes })
}
