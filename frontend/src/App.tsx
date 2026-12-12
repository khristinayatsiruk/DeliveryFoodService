import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { CartProvider } from './cart/CartContext'
import { Layout } from './components/Layout'
import { RequireAdmin } from './components/RequireAdmin'
import { RequireCustomer } from './components/RequireCustomer'
import { ToastProvider } from './components/Toasts'
import { NotificationsProvider } from './notifications/NotificationsContext'
import { LoginPage, RegisterPage } from './pages/AuthPages'
import { AddressesPage, CabinetLayout, CabinetOverviewPage, FavoritesPage, LoyaltyPage, ProfilePage } from './pages/CabinetPage'
import { CartPage } from './pages/CartPage'
import { CatalogPage } from './pages/CatalogPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { NotificationsPage } from './pages/NotificationsPage'
import { OrderPage } from './pages/OrderPage'
import { OrdersPage } from './pages/OrdersPage'
import { RestaurantPage } from './pages/RestaurantPage'
import { AdminCouriersPage } from './pages/admin/AdminCouriersPage'
import { AdminLayout } from './pages/admin/AdminLayout'
import { AdminOrdersPage } from './pages/admin/AdminOrdersPage'
import { AdminReportsPage } from './pages/admin/AdminReportsPage'
import { AdminRestaurantEditPage, AdminRestaurantNewPage, AdminRestaurantsPage } from './pages/admin/AdminRestaurantsPage'
import { AdminSettingsPage } from './pages/admin/AdminSettingsPage'
import { AdminUsersPage } from './pages/admin/AdminUsersPage'
import { DashboardPage } from './pages/admin/DashboardPage'

export function App() {
  return (
    <BrowserRouter>
      <ToastProvider>
        <AuthProvider>
          <CartProvider>
            <NotificationsProvider>
              <Routes>
                <Route path="admin" element={<RequireAdmin><AdminLayout /></RequireAdmin>}>
                  <Route index element={<DashboardPage />} />
                  <Route path="orders" element={<AdminOrdersPage />} />
                  <Route path="couriers" element={<AdminCouriersPage />} />
                  <Route path="restaurants" element={<AdminRestaurantsPage />} />
                  <Route path="restaurants/new" element={<AdminRestaurantNewPage />} />
                  <Route path="restaurants/:id" element={<AdminRestaurantEditPage />} />
                  <Route path="users" element={<AdminUsersPage />} />
                  <Route path="reports" element={<AdminReportsPage />} />
                  <Route path="settings" element={<AdminSettingsPage />} />
                </Route>
                <Route element={<Layout />}>
                  <Route index element={<CatalogPage />} />
                  <Route path="restaurants/:id" element={<RestaurantPage />} />
                  <Route path="login" element={<LoginPage />} />
                  <Route path="register" element={<RegisterPage />} />
                  <Route path="cart" element={<RequireCustomer><CartPage /></RequireCustomer>} />
                  <Route path="orders" element={<RequireCustomer><OrdersPage /></RequireCustomer>} />
                  <Route path="orders/:id" element={<RequireCustomer><OrderPage /></RequireCustomer>} />
                  <Route path="notifications" element={<RequireCustomer><NotificationsPage /></RequireCustomer>} />
                  <Route path="cabinet" element={<RequireCustomer><CabinetLayout /></RequireCustomer>}>
                    <Route index element={<CabinetOverviewPage />} />
                    <Route path="profile" element={<ProfilePage />} />
                    <Route path="addresses" element={<AddressesPage />} />
                    <Route path="loyalty" element={<LoyaltyPage />} />
                    <Route path="favorites" element={<FavoritesPage />} />
                  </Route>
                  <Route path="*" element={<NotFoundPage />} />
                </Route>
              </Routes>
            </NotificationsProvider>
          </CartProvider>
        </AuthProvider>
      </ToastProvider>
    </BrowserRouter>
  )
}
