import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { KeyDots } from '../components/KeyDots'
import { useAuth } from '../features/auth/hooks/useAuth'
import { useMockStore } from '../lib/useMockStore'
import { SiteFooter } from './SiteFooter'

export function AppLayout() {
  const { state, logout } = useAuth()
  const { cartItems } = useMockStore()
  const navigate = useNavigate()

  async function handleLogout() {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="flex min-h-dvh flex-col">
      <header className="top">
        <div className="wrap top__row">
          <Link to="/" className="brand">
            AutoRent <span>Craiova</span>
          </Link>
          <nav aria-label="Main" className="nav">
            <NavLink to="/catalog">Cars</NavLink>
            <NavLink to="/saved">Saved cars</NavLink>
            <NavLink to="/rentals">My rentals</NavLink>
            {state.status === 'authenticated' && state.user.isAdmin && <NavLink to="/admin">Admin</NavLink>}
          </nav>
          <div className="top__user">
            {state.status === 'authenticated' ? (
              <>
                <Link to="/account" className="top__account">
                  {state.user.fullName}
                </Link>
                <Link className="cartlink" to="/cart">
                  Cart <KeyDots filled={cartItems.length} total={3} />
                  <span className="visually-hidden">{cartItems.length} of 3 cars</span>
                </Link>
                <button type="button" onClick={handleLogout} className="btn btn--quiet">
                  Log out
                </button>
              </>
            ) : state.status === 'anonymous' ? (
              <>
                <Link to="/login">Log in</Link>
                <Link to="/register" className="btn">
                  Create account
                </Link>
                <Link className="cartlink" to="/cart">
                  Cart <KeyDots filled={cartItems.length} total={3} />
                  <span className="visually-hidden">{cartItems.length} of 3 cars</span>
                </Link>
              </>
            ) : (
              <Link className="cartlink" to="/cart">
                Cart <KeyDots filled={cartItems.length} total={3} />
                <span className="visually-hidden">{cartItems.length} of 3 cars</span>
              </Link>
            )}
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
