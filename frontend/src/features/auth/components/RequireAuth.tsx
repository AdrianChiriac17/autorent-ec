import type { ReactNode } from 'react'
import { Link, Navigate, useLocation } from 'react-router'
import { Spinner } from '../../../components/Spinner'
import { useAuth } from '../hooks/useAuth'

type Props = {
  children: ReactNode
  /** Also require the admin flag. The API enforces this too; this only avoids showing a dead page. */
  admin?: boolean
}

export function RequireAuth({ children, admin = false }: Props) {
  const { state } = useAuth()
  const location = useLocation()

  if (state.status === 'loading') {
    return <Spinner label="Checking your session" />
  }

  if (state.status === 'anonymous') {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (admin && !state.user.isAdmin) {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 520 }}>
          <div className="slip slip--pad">
            <h1>Admins only</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Your account doesn&apos;t have access to this page.
            </p>
            <Link to="/catalog" className="btn" style={{ marginTop: 8 }}>
              Back to the shop
            </Link>
          </div>
        </div>
      </div>
    )
  }

  return children
}
