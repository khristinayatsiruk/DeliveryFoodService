export type OrderStatus = 'Created' | 'Accepted' | 'Preparing' | 'Delivering' | 'Delivered' | 'Cancelled'
export type DeliveryType = 'Standard' | 'Express' | 'Pickup'
export type PaymentType = 'Online' | 'Cash'
export type RestaurantSort = 'Rating' | 'DeliveryTime' | 'PriceAsc' | 'PriceDesc' | 'Name'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface User {
  id: string
  email: string
  fullName: string
  phone: string | null
  role: 'Customer' | 'Admin' | 'Courier'
  loyaltyCard: string
  bonusBalance: number
  createdAt: string
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: User
}

export interface Address {
  id: string
  label: string
  street: string
  city: string
  latitude: number
  longitude: number
  isDefault: boolean
}

export type AddressRequest = Omit<Address, 'id'>

export interface RestaurantSummary {
  id: string
  name: string
  description: string | null
  cuisine: string
  address: string
  rating: number
  reviewsCount: number
  avgDeliveryMinutes: number
  minOrderAmount: number
  avgDishPrice: number | null
  opensAt: string
  closesAt: string
  isOpenNow: boolean
  isActive: boolean
  imageUrl: string | null
}

export interface Dish {
  id: string
  categoryId: string
  name: string
  description: string | null
  price: number
  weightGrams: number | null
  imageUrl: string | null
  isAvailable: boolean
}

export interface MenuCategory {
  id: string
  name: string
  sortOrder: number
  dishes: Dish[]
}

export interface RestaurantDetails extends Omit<RestaurantSummary, 'avgDishPrice'> {
  latitude: number
  longitude: number
  menu: MenuCategory[]
}

export interface Review {
  id: string
  authorName: string
  rating: number
  text: string | null
  createdAt: string
}

export interface RestaurantFilter {
  search?: string
  cuisines?: string[]
  minPrice?: number
  maxPrice?: number
  maxDeliveryMinutes?: number
  minRating?: number
  openNow?: boolean
  sort?: RestaurantSort
  page?: number
  pageSize?: number
}

export interface CartItem {
  id: string
  dishId: string
  dishName: string
  unitPrice: number
  quantity: number
  total: number
  isAvailable: boolean
}

export interface Cart {
  restaurantId: string | null
  restaurantName: string | null
  minOrderAmount: number
  items: CartItem[]
  subtotal: number
  totalQuantity: number
  meetsMinOrderAmount: boolean
}

export interface RepeatToCartResult {
  cart: Cart
  skippedDishes: string[]
}

export interface CheckoutRequest {
  deliveryType: DeliveryType
  paymentType: PaymentType
  addressId: string | null
  comment: string | null
  useBonus: number
}

export interface PriceAdjustment {
  code: string
  description: string
  amount: number
}

export interface CheckoutQuote {
  restaurantId: string
  restaurantName: string
  deliveryType: DeliveryType
  distanceKm: number
  subtotal: number
  deliveryFee: number
  discount: number
  bonusUsed: number
  total: number
  estimatedMinutes: number
  availableBonus: number
  adjustments: PriceAdjustment[]
  canPlaceOrder: boolean
  validationError: string | null
}

export interface OrderSummary {
  id: string
  restaurantId: string
  restaurantName: string
  status: OrderStatus
  deliveryType: DeliveryType
  paymentType: PaymentType
  total: number
  itemsCount: number
  createdAt: string
  estimatedDeliveryAt: string | null
  customerName: string
  courierName: string | null
}

export interface OrderItem {
  dishId: string
  dishName: string
  unitPrice: number
  quantity: number
  total: number
}

export interface OrderDetails {
  id: string
  customerId: string
  customerName: string
  restaurantId: string
  restaurantName: string
  courierId: string | null
  status: OrderStatus
  deliveryType: DeliveryType
  paymentType: PaymentType
  paymentStatus: string | null
  deliveryAddress: string | null
  deliveryLatitude: number | null
  deliveryLongitude: number | null
  subtotal: number
  deliveryFee: number
  discount: number
  bonusUsed: number
  total: number
  comment: string | null
  createdAt: string
  estimatedDeliveryAt: string | null
  canBeCancelled: boolean
  items: OrderItem[]
  history: { status: OrderStatus; changedAt: string }[]
}

export interface Notification {
  id: string
  type: 'OrderStatus' | 'Bonus' | 'Promotion'
  message: string
  orderId: string | null
  isRead: boolean
  createdAt: string
}

export interface OrderStatusPush {
  orderId: string
  status: OrderStatus
  changedAt: string
}

export interface BonusTransaction {
  id: string
  type: 'Accrual' | 'Redemption' | 'Return'
  amount: number
  orderId: string | null
  createdAt: string
}

export interface LoyaltySummary {
  card: string
  bonusBalance: number
  accrualRate: number
  freeDelivery: boolean
  regularDiscountRate: number
  deliveredOrders: number
  totalSpent: number
  nextCard: string | null
  ordersToNextCard: number | null
  spentToNextCard: number | null
  recentTransactions: BonusTransaction[]
}

export interface CabinetOverview {
  profile: User
  loyalty: LoyaltySummary
  totalOrders: number
  activeOrders: OrderSummary[]
  recentOrders: OrderSummary[]
  favoritesCount: number
  unreadNotifications: number
}

export interface GeoPointDto {
  latitude: number
  longitude: number
}

export interface TrackingPlace extends GeoPointDto {
  name: string
}

export interface TrackingCourier {
  id: string
  fullName: string
  phone: string | null
  vehicle: 'Bicycle' | 'Scooter' | 'Car'
  latitude: number | null
  longitude: number | null
}

export interface OrderTracking {
  orderId: string
  status: OrderStatus
  deliveryType: DeliveryType
  restaurant: TrackingPlace
  destination: TrackingPlace | null
  courier: TrackingCourier | null
  route: GeoPointDto[]
  traveled: GeoPointDto[]
  distanceKm: number | null
  remainingKm: number | null
  progress: number
  estimatedArrivalAt: string | null
  isLive: boolean
}

export interface CourierLocationPush {
  orderId: string
  courierId: string
  latitude: number
  longitude: number
  progress: number
  remainingKm: number
  estimatedArrivalAt: string
  recordedAt: string
}
