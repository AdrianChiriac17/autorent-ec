import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { TextField } from '../../../components/TextField'
import { useAuth } from '../hooks/useAuth'

export function AccountPage() {
  const { state, logout } = useAuth()
  const navigate = useNavigate()
  const user = state.status === 'authenticated' ? state.user : null

  const [fullName, setFullName] = useState(user?.fullName ?? 'Ana Popescu')
  const [phone, setPhone] = useState(user?.phone ?? '0744 123 456')
  const email = user?.email ?? 'ana.popescu@autorent.local'

  const [addressLine, setAddressLine] = useState(user?.addressLine ?? 'Str. Alexandru Ioan Cuza 14, ap. 6')
  const [city, setCity] = useState(user?.city ?? 'Craiova')
  const [county, setCounty] = useState(user?.county ?? 'Dolj')
  const [postalCode, setPostalCode] = useState(user?.postalCode ?? '200585')
  const [country, setCountry] = useState(user?.country ?? 'Romania')

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')

  const [detailsNotice, setDetailsNotice] = useState<string | null>(null)
  const [addressNotice, setAddressNotice] = useState<string | null>(null)
  const [passwordNotice, setPasswordNotice] = useState<string | null>(null)

  async function handleLogout() {
    await logout()
    navigate('/login', { replace: true })
  }

  function handleSaveDetails(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setDetailsNotice('Your details are saved (local preview until PUT /api/v1/users/me is connected).')
  }

  function handleSaveAddress(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setAddressNotice('Your address is saved. We will fill it in at checkout.')
  }

  function handleChangePassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setCurrentPassword('')
    setNewPassword('')
    setPasswordNotice('Your password is changed (local preview).')
  }

  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 760 }}>
        <div className="row row--between">
          <h1>My account</h1>
          {user && (
            <Button variant="secondary" type="button" onClick={handleLogout}>
              Log out
            </Button>
          )}
        </div>

        <div className="stack" style={{ marginTop: 24 }}>
          <form className="slip slip--pad" onSubmit={handleSaveDetails}>
            {detailsNotice && <Alert tone="success">{detailsNotice}</Alert>}
            <h2 style={{ marginBottom: 14 }}>Your details</h2>
            <div className="cols2">
              <TextField label="Full name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
              <TextField
                label="Phone"
                type="tel"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
              />
            </div>
            <TextField
              label="Email"
              type="email"
              value={email}
              disabled
              hint="You log in with this address. It cannot be changed here."
            />
            <Button variant="primary" type="submit">
              Save details
            </Button>
          </form>

          <form className="slip slip--pad" onSubmit={handleSaveAddress}>
            {addressNotice && <Alert tone="success">{addressNotice}</Alert>}
            <h2 style={{ marginBottom: 6 }}>Billing address</h2>
            <p className="muted">Filled in for you at checkout. You have one saved address.</p>
            <TextField
              label="Street and number"
              value={addressLine}
              onChange={(e) => setAddressLine(e.target.value)}
              required
            />
            <div className="cols3">
              <TextField label="City" value={city} onChange={(e) => setCity(e.target.value)} required />
              <TextField label="County" value={county} onChange={(e) => setCounty(e.target.value)} required />
              <TextField label="Postal code" value={postalCode} onChange={(e) => setPostalCode(e.target.value)} required />
            </div>
            <TextField label="Country" value={country} onChange={(e) => setCountry(e.target.value)} required />
            <Button variant="primary" type="submit">
              Save address
            </Button>
          </form>

          <form className="slip slip--pad" onSubmit={handleChangePassword}>
            {passwordNotice && <Alert tone="success">{passwordNotice}</Alert>}
            <h2 style={{ marginBottom: 14 }}>Change password</h2>
            <TextField
              label="Current password"
              type="password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              required
            />
            <TextField
              label="New password"
              type="password"
              minLength={8}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              hint="At least 8 characters."
              required
            />
            <Button variant="secondary" type="submit">
              Change password
            </Button>
          </form>
        </div>
      </div>
    </div>
  )
}
