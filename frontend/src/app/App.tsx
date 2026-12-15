import { Link, Route, Routes } from 'react-router'
import { AdminDashboardPage } from '../features/admin/pages/AdminDashboardPage'
import { AdminFleetPage } from '../features/admin/pages/AdminFleetPage'
import { AdminOrdersPage } from '../features/admin/pages/AdminOrdersPage'
import { AdminReviewsPage } from '../features/admin/pages/AdminReviewsPage'
import { AdminUsersPage } from '../features/admin/pages/AdminUsersPage'
import { RequireAuth } from '../features/auth/components/RequireAuth'
import { AccountPage } from '../features/auth/pages/AccountPage'
import { LoginPage } from '../features/auth/pages/LoginPage'
import { RegisterPage } from '../features/auth/pages/RegisterPage'
import { CarPage } from '../features/car-details/pages/CarPage'
import { ModelPage } from '../features/car-details/pages/ModelPage'
import { CartPage } from '../features/cart/pages/CartPage'
import { CatalogPage } from '../features/catalog/pages/CatalogPage'
import { CheckoutPage } from '../features/checkout/pages/CheckoutPage'
import { OrderPlacedPage } from '../features/checkout/pages/OrderPlacedPage'
import { RentalDetailPage } from '../features/orders/pages/RentalDetailPage'
import { RentalsPage } from '../features/orders/pages/RentalsPage'
import { SavedCarsPage } from '../features/wishlist/pages/SavedCarsPage'
import { AdminLayout } from './AdminLayout'
import { AppLayout } from './AppLayout'
import { HomePage } from './HomePage'

export function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route index element={<HomePage />} />
        <Route path="catalog" element={<CatalogPage />} />
        <Route path="brands/:brandId" element={<CatalogPage />} />
        <Route path="models/:id" element={<ModelPage />} />
        <Route path="cars/:id" element={<CarPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="checkout" element={<CheckoutPage />} />
        <Route path="orders/placed" element={<OrderPlacedPage />} />
        <Route path="orders/:orderNumber/placed" element={<OrderPlacedPage />} />
        <Route path="rentals" element={<RentalsPage />} />
        <Route path="rentals/:orderNumber" element={<RentalDetailPage />} />
        <Route path="saved" element={<SavedCarsPage />} />
        <Route
          path="account"
          element={
            <RequireAuth>
              <AccountPage />
            </RequireAuth>
          }
        />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="*" element={<NotFound />} />
      </Route>
      <Route
        path="admin"
        element={
          <RequireAuth admin>
            <AdminLayout />
          </RequireAuth>
        }
      >
        <Route index element={<AdminDashboardPage />} />
        <Route path="orders" element={<AdminOrdersPage />} />
        <Route path="fleet" element={<AdminFleetPage />} />
        <Route path="reviews" element={<AdminReviewsPage />} />
        <Route path="users" element={<AdminUsersPage />} />
      </Route>
    </Routes>
  )
}

function NotFound() {
  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 520 }}>
        <div className="slip slip--pad">
          <h1>Page not found</h1>
          <p className="muted" style={{ marginTop: 8 }}>
            That link doesn&apos;t match any page in the shop.
          </p>
          <Link to="/" className="btn btn--primary" style={{ marginTop: 8 }}>
            Back to the home page
          </Link>
        </div>
      </div>
    </div>
  )
}
