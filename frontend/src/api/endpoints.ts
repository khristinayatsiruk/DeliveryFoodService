import { http } from './client'
import type {
  Address,
  AddressRequest,
  AuthResponse,
  CabinetOverview,
  Cart,
  CheckoutQuote,
  CheckoutRequest,
  LoyaltySummary,
  BonusTransaction,
  Notification,
  OrderDetails,
  OrderStatus,
  OrderSummary,
  OrderTracking,
  PagedResult,
  PaymentType,
  RepeatToCartResult,
  RestaurantDetails,
  RestaurantFilter,
  RestaurantSummary,
  Review,
  User
} from './types'

export const authApi = {
  login: (email: string, password: string) => http.post<AuthResponse>('/api/auth/login', { email, password }),
  register: (data: { email: string; password: string; fullName: string; phone: string | null }) =>
    http.post<AuthResponse>('/api/auth/register', data)
}

export const profileApi = {
  get: () => http.get<User>('/api/profile'),
  update: (fullName: string, phone: string | null) => http.put<User>('/api/profile', { fullName, phone }),
  changePassword: (currentPassword: string, newPassword: string) =>
    http.put<void>('/api/profile/password', { currentPassword, newPassword }),
  addresses: () => http.get<Address[]>('/api/profile/addresses'),
  addAddress: (data: AddressRequest) => http.post<Address>('/api/profile/addresses', data),
  updateAddress: (id: string, data: AddressRequest) => http.put<Address>(`/api/profile/addresses/${id}`, data),
  deleteAddress: (id: string) => http.del<void>(`/api/profile/addresses/${id}`)
}

export const catalogApi = {
  cuisines: () => http.get<string[]>('/api/cuisines'),
  restaurants: (filter: RestaurantFilter) => http.get<PagedResult<RestaurantSummary>>('/api/restaurants', { ...filter }),
  restaurant: (id: string) => http.get<RestaurantDetails>(`/api/restaurants/${id}`),
  reviews: (id: string, page = 1) => http.get<PagedResult<Review>>(`/api/restaurants/${id}/reviews`, { page, pageSize: 10 }),
  addReview: (id: string, orderId: string, rating: number, text: string | null) =>
    http.post<Review>(`/api/restaurants/${id}/reviews`, { orderId, rating, text })
}

export const cartApi = {
  get: () => http.get<Cart>('/api/cart'),
  add: (dishId: string, quantity: number, replaceCart = false) =>
    http.post<Cart>('/api/cart/items', { dishId, quantity, replaceCart }),
  update: (itemId: string, quantity: number) => http.put<Cart>(`/api/cart/items/${itemId}`, { quantity }),
  remove: (itemId: string) => http.del<Cart>(`/api/cart/items/${itemId}`),
  clear: () => http.del<void>('/api/cart'),
  fromOrder: (orderId: string) => http.post<RepeatToCartResult>(`/api/cart/from-order/${orderId}`)
}

export const ordersApi = {
  quote: (data: CheckoutRequest) => http.post<CheckoutQuote>('/api/orders/quote', data),
  checkout: (data: CheckoutRequest) => http.post<OrderDetails>('/api/orders/checkout', data),
  list: (status: OrderStatus | undefined, page: number) =>
    http.get<PagedResult<OrderSummary>>('/api/orders', { status, page, pageSize: 10 }),
  get: (id: string) => http.get<OrderDetails>(`/api/orders/${id}`),
  tracking: (id: string) => http.get<OrderTracking>(`/api/orders/${id}/tracking`),
  cancel: (id: string) => http.post<OrderDetails>(`/api/orders/${id}/cancel`),
  reorder: (id: string, paymentType: PaymentType | null) =>
    http.post<OrderDetails>(`/api/orders/${id}/reorder`, { paymentType, useBonus: 0 })
}

export const favoritesApi = {
  list: () => http.get<RestaurantSummary[]>('/api/favorites'),
  ids: () => http.get<string[]>('/api/favorites/ids'),
  add: (restaurantId: string) => http.put<void>(`/api/favorites/${restaurantId}`),
  remove: (restaurantId: string) => http.del<void>(`/api/favorites/${restaurantId}`)
}

export const notificationsApi = {
  list: (unreadOnly: boolean, page: number) =>
    http.get<PagedResult<Notification>>('/api/notifications', { unreadOnly, page, pageSize: 15 }),
  unreadCount: () => http.get<number>('/api/notifications/unread-count'),
  markRead: (id: string) => http.post<Notification>(`/api/notifications/${id}/read`),
  markAllRead: () => http.post<number>('/api/notifications/read-all')
}

export const loyaltyApi = {
  summary: () => http.get<LoyaltySummary>('/api/loyalty'),
  transactions: (page: number) => http.get<PagedResult<BonusTransaction>>('/api/loyalty/transactions', { page, pageSize: 10 })
}

export const cabinetApi = {
  overview: () => http.get<CabinetOverview>('/api/cabinet')
}
