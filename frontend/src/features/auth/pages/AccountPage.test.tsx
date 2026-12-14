import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { RequireAuth } from '../components/RequireAuth'
import { AccountPage } from './AccountPage'

const baseUser = {
  id: 2,
  email: 'ana.popescu@autorent.local',
  fullName: 'Ana Popescu',
  phone: '+40 700 000 002',
  isAdmin: false,
  addressLine: 'Calea Bucuresti 10',
  city: 'Craiova',
  county: 'Dolj',
  postalCode: '200515',
  country: 'Romania',
}

function renderAccount() {
  return renderWithProviders(
    <Routes>
      <Route path="/login" element={<p>Login page</p>} />
      <Route
        path="/account"
        element={
          <RequireAuth>
            <AccountPage />
          </RequireAuth>
        }
      />
    </Routes>,
    { route: '/account' },
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('AccountPage', () => {
  it('saves updated address to PUT /api/v1/users/me with bearer token', async () => {
    tokenStorage.set('valid-token')
    const updatedUser = { ...baseUser, city: 'Slatina', postalCode: '230001' }
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(200, baseUser))
      .mockResolvedValueOnce(jsonResponse(200, updatedUser))
    vi.stubGlobal('fetch', fetchMock)

    renderAccount()

    const cityInput = await screen.findByLabelText('City')
    await userEvent.clear(cityInput)
    await userEvent.type(cityInput, 'Slatina')
    await userEvent.click(screen.getByRole('button', { name: 'Save address' }))

    expect(await screen.findByRole('status')).toHaveTextContent('Your address is saved.')
    expect(fetchMock).toHaveBeenCalledTimes(2)
    const [url, init] = fetchMock.mock.calls[1] as [string, RequestInit]
    expect(url.endsWith('/api/v1/users/me')).toBe(true)
    expect(init.method).toBe('PUT')
    expect(init.headers).toMatchObject({ Authorization: 'Bearer valid-token' })
  })

  it('shows a 422 password error without logging the user out', async () => {
    tokenStorage.set('valid-token')
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(200, baseUser))
      .mockResolvedValueOnce(
        jsonResponse(422, {
          title: 'Current password is incorrect.',
          code: 'auth.current_password_invalid',
        }),
      )
    vi.stubGlobal('fetch', fetchMock)

    renderAccount()

    await userEvent.type(await screen.findByLabelText('Current password'), 'wrong-pass')
    await userEvent.type(screen.getByLabelText('New password'), 'new-valid-password')
    await userEvent.click(screen.getByRole('button', { name: 'Change password' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Current password is incorrect.')
    expect(tokenStorage.get()).toBe('valid-token')
    expect(screen.queryByText('Login page')).not.toBeInTheDocument()
  })
})
