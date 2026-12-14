import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { Spinner } from '../../../components/Spinner'
import { StatusChip } from '../../../components/StatusChip'
import { Switch } from '../../../components/Switch'
import { useAuth } from '../../auth/hooks/useAuth'
import { useAdminUsers } from '../hooks/useAdminUsers'
import type { AdminUser } from '../types'

export function AdminUsersPage() {
  const { state: auth } = useAuth()
  const currentUserId = auth.status === 'authenticated' ? auth.user.id : null

  // Search and page live in the URL, so the view survives refreshes and can be shared.
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const search = params.get('q') ?? ''
  const [searchInput, setSearchInput] = useState(search)

  useEffect(() => {
    const handle = setTimeout(() => {
      if (searchInput.trim() !== search) {
        setParams(searchInput.trim() ? { q: searchInput.trim() } : {}, { replace: true })
      }
    }, 300)
    return () => clearTimeout(handle)
  }, [searchInput, search, setParams])

  const { state, savingId, rowError, updateAccess } = useAdminUsers(page, search)

  const goToPage = (next: number) => {
    const nextParams = new URLSearchParams(params)
    nextParams.set('page', String(next))
    setParams(nextParams)
  }

  return (
    <div className="page">
      <div className="wrap">
        <h1>Users</h1>
        <div className="row row--between" style={{ margin: '20px 0' }}>
          <p className="muted" style={{ margin: 0 }}>
            {state.status === 'ready'
              ? `${state.data.totalCount} ${state.data.totalCount === 1 ? 'account' : 'accounts'}`
              : 'Loading accounts'}
          </p>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder="Name or email"
            aria-label="Search users"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>

        {state.status === 'loading' && <Spinner label="Loading users" />}
        {state.status === 'error' && <Alert>{state.error.message}</Alert>}
        {state.status === 'ready' && state.data.items.length === 0 && (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>No user matches</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              {search ? `No accounts match “${search}”. Check the spelling or search by email.` : 'There are no users yet.'}
            </p>
          </div>
        )}

        {state.status === 'ready' && state.data.items.length > 0 && (
          <>
            <div className="slip tablewrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>Email</th>
                    <th>City</th>
                    <th>Admin</th>
                    <th>Can log in</th>
                  </tr>
                </thead>
                <tbody>
                  {state.data.items.map((user) => (
                    <UserRow
                      key={user.id}
                      user={user}
                      isSelf={user.id === currentUserId}
                      saving={savingId === user.id}
                      error={rowError?.id === user.id ? rowError.message : undefined}
                      onChange={(request) => updateAccess(user.id, request)}
                    />
                  ))}
                </tbody>
              </table>
            </div>

            {state.data.totalPages > 1 && (
              <nav aria-label="Pagination" className="pager">
                <span className="muted">
                  Page {state.data.page} of {state.data.totalPages}
                </span>
                <div className="row">
                  <Button variant="secondary" disabled={page <= 1} onClick={() => goToPage(page - 1)}>
                    ← Previous
                  </Button>
                  <Button
                    variant="secondary"
                    disabled={page >= state.data.totalPages}
                    onClick={() => goToPage(page + 1)}
                  >
                    Next →
                  </Button>
                </div>
              </nav>
            )}
          </>
        )}

        <p className="fine">
          You cannot remove your own admin rights or block your own account. A blocked user is logged out on their next
          request.
        </p>
      </div>
    </div>
  )
}

type RowProps = {
  user: AdminUser
  isSelf: boolean
  saving: boolean
  error?: string
  onChange: (request: { isAdmin?: boolean; isAccountActive?: boolean }) => void
}

function UserRow({ user, isSelf, saving, error, onChange }: RowProps) {
  return (
    <tr>
      <td>
        <b>{user.fullName}</b> {isSelf && <StatusChip>You</StatusChip>}
        {error && (
          <p className="muted" style={{ margin: '4px 0 0', color: 'var(--stamp-red)' }}>
            {error}
          </p>
        )}
      </td>
      <td>{user.email}</td>
      <td>{user.city ?? '—'}</td>
      <td>
        <Switch
          label={`${user.fullName} is an admin`}
          checked={user.isAdmin}
          disabled={saving || isSelf}
          onChange={(isAdmin) => onChange({ isAdmin })}
        />
      </td>
      <td>
        <Switch
          label={`${user.fullName} can log in`}
          checked={user.isAccountActive}
          disabled={saving || isSelf}
          onChange={(isAccountActive) => onChange({ isAccountActive })}
        />
      </td>
    </tr>
  )
}
