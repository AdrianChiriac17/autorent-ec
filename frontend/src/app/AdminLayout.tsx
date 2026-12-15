import { Link, NavLink, Outlet } from 'react-router'
import { SiteFooter } from './SiteFooter'

export function AdminLayout() {
  return (
    <div className="flex min-h-dvh flex-col">
      <header className="top top--admin">
        <div className="wrap top__row">
          <Link to="/admin" className="brand">
            AutoRent <span>admin</span>
          </Link>
          <nav aria-label="Admin" className="nav">
            <NavLink to="/admin" end>
              Dashboard
            </NavLink>
            <NavLink to="/admin/orders">Orders</NavLink>
            <NavLink to="/admin/fleet">Fleet</NavLink>
            <NavLink to="/admin/reviews">Reviews</NavLink>
            <NavLink to="/admin/users">Users</NavLink>
          </nav>
          <div className="top__user">
            <Link to="/catalog">Back to the shop</Link>
          </div>
        </div>
      </header>
      <main className="flex-1">
        <Outlet />
      </main>
      <SiteFooter />
    </div>
  )
}
