import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { CartProvider } from '../../cart/CartProvider'
import { SavedCarsPage } from './SavedCarsPage'

const userProfile = {
  id: 2,
  email: 'ana@autorent.local',
  fullName: 'Ana Popescu',
  phone: null,
  isAdmin: false,
  addressLine: null,
  city: null,
  county: null,
  postalCode: null,
  country: null,
}

const emptyCart = {
  items: [],
  maxItems: 3,
  subtotal: 0,
  currency: 'RON',
  allAvailable: true,
  availableExtraOptions: [],
}

const savedItems = [
  {
    carId: 2,
    carModelId: 1,
    brandName: 'Dacia',
    modelName: 'Logan',
    modelYear: 2024,
    seats: 5,
    licensePlate: 'DJ-02-ARC',
    status: 'Available',
    basePricePerDay: 150,
    dailyRate: 223,
    isAvailable: true,
    primaryImageUrl: '/images/cars/logan.png',
    features: [
      {
        carFeatureId: 2,
        featureDefinitionId: 4,
        name: 'Automatic',
        featureGroup: 'Transmission',
        uniquePerCar: true,
        extraPricePerDay: 25,
      },
    ],
  },
]

function renderSaved() {
  return renderWithProviders(
    <CartProvider>
      <Routes>
        <Route path="/saved" element={<SavedCarsPage />} />
        <Route path="/cart" element={<p>Cart page reached</p>} />
      </Routes>
    </CartProvider>,
    { route: '/saved' },
  )
}

afterEach(() => {
  vi.unstubAllGlobals()
  tokenStorage.clear()
})

describe('SavedCarsPage', () => {
  it('loads saved cars from /api/v1/wishlist and removes an item', async () => {
    tokenStorage.set('valid-token')
    const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.includes('/auth/me')) return Promise.resolve(jsonResponse(200, userProfile))
      if (url.endsWith('/cart') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, emptyCart))
      }
      if (url.includes('/wishlist') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, savedItems))
      }
      if (url.endsWith('/wishlist/2') && init?.method === 'DELETE') {
        return Promise.resolve(new Response(null, { status: 204 }))
      }
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderSaved()

    expect(await screen.findByText('DJ-02-ARC')).toBeInTheDocument()
    expect(screen.getByText('Dacia Logan 2024')).toBeInTheDocument()
    expect(screen.getByText('Free for your dates')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Remove' }))

    expect(await screen.findByText('No saved cars')).toBeInTheDocument()
  })

  it('moves a saved car to cart and removes it from wishlist', async () => {
    tokenStorage.set('valid-token')
    const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.includes('/auth/me')) return Promise.resolve(jsonResponse(200, userProfile))
      if (url.endsWith('/cart') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, emptyCart))
      }
      if (url.includes('/wishlist') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, savedItems))
      }
      if (url.endsWith('/cart/items') && init?.method === 'POST') {
        return Promise.resolve(jsonResponse(201, { ...emptyCart, items: [{ id: 10 }] }))
      }
      if (url.endsWith('/wishlist/2') && init?.method === 'DELETE') {
        return Promise.resolve(new Response(null, { status: 204 }))
      }
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderSaved()

    const moveBtn = await screen.findByRole('button', { name: 'Move to cart' })
    await userEvent.click(moveBtn)

    await waitFor(() => {
      expect(screen.getByText('Cart page reached')).toBeInTheDocument()
    })

    const cartCall = fetchMock.mock.calls.find(
      ([url, init]) => String(url).endsWith('/cart/items') && init?.method === 'POST',
    )
    const deleteCall = fetchMock.mock.calls.find(
      ([url, init]) => String(url).endsWith('/wishlist/2') && init?.method === 'DELETE',
    )
    expect(cartCall).toBeDefined()
    expect(deleteCall).toBeDefined()
  })
})
