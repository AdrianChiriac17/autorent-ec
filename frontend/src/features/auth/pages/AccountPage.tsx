import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { TextField } from '../../../components/TextField'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../hooks/useAuth'
import type { UpdateProfileRequest, UserProfile } from '../types'

export function AccountPage() {
  const { state, logout, updateProfile } = useAuth()
  const navigate = useNavigate()

  if (state.status !== 'authenticated') {
    return null
  }

  async function handleLogout() {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <AccountForms
      key={state.user.id}
      user={state.user}
      onLogout={handleLogout}
      onUpdateProfile={updateProfile}
    />
  )
}

function AccountForms({
  user,
  onLogout,
  onUpdateProfile,
}: {
  user: UserProfile
  onLogout: () => Promise<void>
  onUpdateProfile: (request: UpdateProfileRequest) => Promise<UserProfile>
}) {
  const [fullName, setFullName] = useState(user.fullName)
  const [phone, setPhone] = useState(user.phone ?? '')

  const [addressLine, setAddressLine] = useState(user.addressLine ?? '')
  const [city, setCity] = useState(user.city ?? '')
  const [county, setCounty] = useState(user.county ?? '')
  const [postalCode, setPostalCode] = useState(user.postalCode ?? '')
  const [country, setCountry] = useState(user.country ?? '')

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')

  const [savingDetails, setSavingDetails] = useState(false)
  const [detailsNotice, setDetailsNotice] = useState<string | null>(null)
  const [detailsError, setDetailsError] = useState<ApiError | null>(null)

  const [savingAddress, setSavingAddress] = useState(false)
  const [addressNotice, setAddressNotice] = useState<string | null>(null)
  const [addressError, setAddressError] = useState<ApiError | null>(null)

  const [savingPassword, setSavingPassword] = useState(false)
  const [passwordNotice, setPasswordNotice] = useState<string | null>(null)
  const [passwordError, setPasswordError] = useState<ApiError | null>(null)

  function buildProfilePayload(): UpdateProfileRequest {
    return {
      fullName,
      phone: phone.trim() || null,
      addressLine: addressLine.trim() || null,
      city: city.trim() || null,
      county: county.trim() || null,
      postalCode: postalCode.trim() || null,
      country: country.trim() || null,
    }
  }

  async function handleSaveDetails(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSavingDetails(true)
    setDetailsNotice(null)
    setDetailsError(null)
    try {
      await onUpdateProfile(buildProfilePayload())
      setDetailsNotice('Your details are saved.')
    } catch (err) {
      setDetailsError(err instanceof ApiError ? err : new ApiError(0, 'unknown', 'Could not save your details.'))
    } finally {
      setSavingDetails(false)
    }
  }

  async function handleSaveAddress(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSavingAddress(true)
    setAddressNotice(null)
    setAddressError(null)
    try {
      await onUpdateProfile(buildProfilePayload())
      setAddressNotice('Your address is saved. We will fill it in at checkout.')
    } catch (err) {
      setAddressError(err instanceof ApiError ? err : new ApiError(0, 'unknown', 'Could not save your address.'))
    } finally {
      setSavingAddress(false)
    }
  }

  async function handleChangePassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSavingPassword(true)
    setPasswordNotice(null)
    setPasswordError(null)
    try {
      await onUpdateProfile({
        ...buildProfilePayload(),
        currentPassword,
        newPassword,
      })
      setCurrentPassword('')
      setNewPassword('')
      setPasswordNotice('Your password is changed.')
    } catch (err) {
      setPasswordError(err instanceof ApiError ? err : new ApiError(0, 'unknown', 'Could not change your password.'))
    } finally {
      setSavingPassword(false)
    }
  }

  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 760 }}>
        <div className="row row--between">
          <h1>My account</h1>
          <Button variant="secondary" type="button" onClick={onLogout}>
            Log out
          </Button>
        </div>

        <div className="stack" style={{ marginTop: 24 }}>
          <form className="slip slip--pad" onSubmit={handleSaveDetails} noValidate>
            {detailsNotice && <Alert tone="success">{detailsNotice}</Alert>}
            {detailsError && Object.keys(detailsError.fieldErrors).length === 0 && (
              <Alert>{detailsError.message}</Alert>
            )}
            <h2 style={{ marginBottom: 14 }}>Your details</h2>
            <div className="cols2">
              <TextField
                label="Full name"
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                error={detailsError?.fieldErrors.fullName?.[0]}
                required
              />
              <TextField
                label="Phone"
                type="tel"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                error={detailsError?.fieldErrors.phone?.[0]}
              />
            </div>
            <TextField
              label="Email"
              type="email"
              value={user.email}
              disabled
              hint="You log in with this address. It cannot be changed here."
            />
            <Button variant="primary" type="submit" busy={savingDetails}>
              Save details
            </Button>
          </form>

          <form className="slip slip--pad" onSubmit={handleSaveAddress} noValidate>
            {addressNotice && <Alert tone="success">{addressNotice}</Alert>}
            {addressError && Object.keys(addressError.fieldErrors).length === 0 && (
              <Alert>{addressError.message}</Alert>
            )}
            <h2 style={{ marginBottom: 6 }}>Billing address</h2>
            <p className="muted">Filled in for you at checkout. You have one saved address.</p>
            <TextField
              label="Street and number"
              value={addressLine}
              onChange={(e) => setAddressLine(e.target.value)}
              error={addressError?.fieldErrors.addressLine?.[0]}
            />
            <div className="cols3">
              <TextField
                label="City"
                value={city}
                onChange={(e) => setCity(e.target.value)}
                error={addressError?.fieldErrors.city?.[0]}
              />
              <TextField
                label="County"
                value={county}
                onChange={(e) => setCounty(e.target.value)}
                error={addressError?.fieldErrors.county?.[0]}
              />
              <TextField
                label="Postal code"
                value={postalCode}
                onChange={(e) => setPostalCode(e.target.value)}
                error={addressError?.fieldErrors.postalCode?.[0]}
              />
            </div>
            <TextField
              label="Country"
              value={country}
              onChange={(e) => setCountry(e.target.value)}
              error={addressError?.fieldErrors.country?.[0]}
            />
            <Button variant="primary" type="submit" busy={savingAddress}>
              Save address
            </Button>
          </form>

          <form className="slip slip--pad" onSubmit={handleChangePassword} noValidate>
            {passwordNotice && <Alert tone="success">{passwordNotice}</Alert>}
            {passwordError && Object.keys(passwordError.fieldErrors).length === 0 && (
              <Alert>{passwordError.message}</Alert>
            )}
            <h2 style={{ marginBottom: 14 }}>Change password</h2>
            <TextField
              label="Current password"
              type="password"
              autoComplete="current-password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              error={passwordError?.fieldErrors.currentPassword?.[0]}
              required
            />
            <TextField
              label="New password"
              type="password"
              autoComplete="new-password"
              minLength={8}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              error={passwordError?.fieldErrors.newPassword?.[0]}
              hint="At least 8 characters."
              required
            />
            <Button variant="secondary" type="submit" busy={savingPassword}>
              Change password
            </Button>
          </form>
        </div>
      </div>
    </div>
  )
}
