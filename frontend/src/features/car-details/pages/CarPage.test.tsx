import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { CartProvider } from '../../cart/CartProvider'
import { CarPage } from './CarPage'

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

const carDetail = {
  id: 2,
  carModelId: 1,
  brandName: 'Dacia',
  modelName: 'Logan',
  modelYear: 2024,
  seats: 5,
  modelDescription: 'Practical saloon.',
  vin: 'UU1LOGAN024000002',
  licensePlate: 'DJ-02-ARC',
  status: 'Available',
  basePricePerDay: 150,
  dailyRate: 223,
  isAvailable: true,
  images: [{ id: 1, imageUrl: '/images/cars/logan.png', sortOrder: 0, isPrimary: true }],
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
}

const extraOptions = [{ id: 7, name: 'Child seat', price: 15, pricingType: 'PerDay' }]

const emptyCart = {
  items: [],
  maxItems: 3,
  subtotal: 0,
  currency: 'RON',
  allAvailable: true,
  availableExtraOptions: extraOptions,
}

function renderCar(route = '/cars/dj-02-arc') {
  return renderWithProviders(
    <CartProvider>
      <Routes>
        <Route path="/cars/:id" element={<CarPage />} />
        <Route path="/cart" element={<p>Cart page reached</p>} />
      </Routes>
    </CartProvider>,
    { route },
  )
}

afterEach(() => {
  vi.unstubAllGlobals()
  tokenStorage.clear()
})

describe('CarPage', () => {
  it('loads by license plate and posts selected car and extras to the real cart API', async () => {
    tokenStorage.set('valid-token')
    const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.includes('/auth/me')) return Promise.resolve(jsonResponse(200, userProfile))
      if (url.endsWith('/cart') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, emptyCart))
      }
      if (url.includes('/cars/by-plate/dj-02-arc')) return Promise.resolve(jsonResponse(200, carDetail))
      if (url.includes('/extra-options')) return Promise.resolve(jsonResponse(200, extraOptions))
      if (url.includes('/cars?carModelId=1')) return Promise.resolve(jsonResponse(200, []))
      if (url.endsWith('/wishlist') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, []))
      }
      if (url.endsWith('/cart/items') && init?.method === 'POST') {
        return Promise.resolve(jsonResponse(201, { ...emptyCart, items: [{ id: 99 }] }))
      }
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderCar('/cars/dj-02-arc')

    expect(await screen.findByText('DJ-02-ARC')).toBeInTheDocument()
    expect(screen.getByText(/223 lei a day/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('checkbox', { name: /Child seat/ }))
    await userEvent.click(screen.getByRole('button', { name: 'Add to cart' }))

    await waitFor(() => {
      expect(screen.getByText('Cart page reached')).toBeInTheDocument()
    })

    const postCall = fetchMock.mock.calls.find(
      ([url, init]) => String(url).endsWith('/cart/items') && init?.method === 'POST',
    )
    expect(postCall).toBeDefined()
    const body = JSON.parse(String(postCall?.[1]?.body)) as { carId: number; extraOptionIds: number[] }
    expect(body.carId).toBe(2)
    expect(body.extraOptionIds).toEqual([7])
  })

  it('toggles saved car via POST and DELETE /api/v1/wishlist', async () => {
    tokenStorage.set('valid-token')
    const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.includes('/auth/me')) return Promise.resolve(jsonResponse(200, userProfile))
      if (url.endsWith('/cart') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, emptyCart))
      }
      if (url.includes('/cars/by-plate/dj-02-arc')) return Promise.resolve(jsonResponse(200, carDetail))
      if (url.includes('/extra-options')) return Promise.resolve(jsonResponse(200, extraOptions))
      if (url.includes('/cars?carModelId=1')) return Promise.resolve(jsonResponse(200, []))
      if (url.endsWith('/wishlist') && (!init?.method || init.method === 'GET')) {
        return Promise.resolve(jsonResponse(200, []))
      }
      if (url.endsWith('/wishlist') && init?.method === 'POST') {
        return Promise.resolve(jsonResponse(201, { carId: 2, licensePlate: 'DJ-02-ARC' }))
      }
      if (url.endsWith('/wishlist/2') && init?.method === 'DELETE') {
        return Promise.resolve(new Response(null, { status: 204 }))
      }
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderCar('/cars/dj-02-arc')

    const saveBtn = await screen.findByRole('button', { name: 'Save this car for later' })
    await userEvent.click(saveBtn)

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Remove from saved cars' })).toBeInTheDocument()
    })

    await userEvent.click(screen.getByRole('button', { name: 'Remove from saved cars' }))

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Save this car for later' })).toBeInTheDocument()
    })
  })
})
