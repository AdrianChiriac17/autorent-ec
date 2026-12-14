import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { CartProvider } from '../../cart/CartProvider'
import type { Cart } from '../../cart/types'
import type { OrderDetail } from '../../orders/types'
import { CheckoutPage } from './CheckoutPage'
import { OrderPlacedPage } from './OrderPlacedPage'

const user = {
  id: 2,
  email: 'ana@autorent.local',
  fullName: 'Ana Popescu',
  phone: '+40 744 123 456',
  isAdmin: false,
  addressLine: 'Str. Cuza 14',
  city: 'Craiova',
  county: 'Dolj',
  postalCode: '200585',
  country: 'Romania',
}

const cart: Cart = {
  maxItems: 3,
  subtotal: 310,
  currency: 'RON',
  allAvailable: true,
  availableExtraOptions: [],
  items: [
    {
      id: 10,
      carId: 1,
      carModelId: 1,
      brandName: 'Dacia',
      modelName: 'Logan',
      modelYear: 2024,
      licensePlate: 'DJ-01-ARC',
      imageUrl: null,
      startDate: '2027-05-10T10:00:00Z',
      endDate: '2027-05-12T10:00:00Z',
      rentalDays: 2,
      basePricePerDay: 150,
      dailyRate: 155,
      extrasTotal: 0,
      lineTotal: 310,
      isAvailable: true,
      unavailableReason: null,
      features: [{ carFeatureId: 1, name: 'Parking sensors', pricePerDay: 5 }],
      extraOptions: [],
    },
  ],
}

const pickupLocations = [
  { id: 1, name: 'AutoRent office', address: 'Str. Unirii 1, Craiova', fee: 0 },
  { id: 2, name: 'Craiova International Airport', address: 'Calea Bucuresti 325', fee: 50 },
]

const createdOrder: OrderDetail = {
  id: 42,
  orderNumber: 'AR-2027-123456',
  status: 'New',
  paymentStatus: 'Unpaid',
  subtotal: 310,
  pickupFee: 50,
  totalAmount: 360,
  currency: 'RON',
  pickupLocationId: 2,
  pickupLocationName: 'Craiova International Airport',
  pickupLocationAddress: 'Calea Bucuresti 325',
  billingAddressSnapshot: 'Ana Popescu\nStr. Cuza 14\n200585 Craiova, Dolj, Romania',
  createdAt: '2027-05-01T10:00:00Z',
  canCancel: true,
  items: [
    {
      id: 99,
      carId: 1,
      carModelId: 1,
      licensePlate: 'DJ-01-ARC',
      description: 'Dacia Logan 2024 (DJ-01-ARC)',
      imageUrl: null,
      startDate: '2027-05-10T10:00:00Z',
      endDate: '2027-05-12T10:00:00Z',
      rentalDays: 2,
      basePricePerDay: 150,
      dailyRate: 155,
      extrasTotal: 0,
      lineTotal: 310,
      bookingReference: null,
      reservationStatus: null,
      features: [{ carFeatureId: 1, name: 'Parking sensors', pricePerDay: 5 }],
      extraOptions: [],
    },
  ],
}

afterEach(() => {
  tokenStorage.clear()
  vi.unstubAllGlobals()
})

describe('CheckoutPage', () => {
  it('previews pickup fees from server and places an unpaid order', async () => {
    tokenStorage.set('token-123')

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string, init?: RequestInit) => {
        const method = init?.method ?? 'GET'
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, user))
        if (input.endsWith('/cart')) return Promise.resolve(jsonResponse(200, cart))
        if (input.endsWith('/pickup-locations')) return Promise.resolve(jsonResponse(200, pickupLocations))
        if (input.endsWith('/checkout/preview') && method === 'POST') {
          const body = JSON.parse(String(init?.body ?? '{}')) as { pickupLocationId: number }
          const loc = pickupLocations.find((p) => p.id === body.pickupLocationId) ?? pickupLocations[0]!
          return Promise.resolve(
            jsonResponse(200, {
              items: cart.items,
              pickupLocation: loc,
              subtotal: 310,
              pickupFee: loc.fee,
              totalAmount: 310 + loc.fee,
              currency: 'RON',
              allAvailable: true,
            }),
          )
        }
        if (input.endsWith('/checkout/orders') && method === 'POST') {
          return Promise.resolve(jsonResponse(201, createdOrder))
        }
        if (input.includes('/orders/by-number/AR-2027-123456')) {
          return Promise.resolve(jsonResponse(200, createdOrder))
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <CartProvider>
        <Routes>
          <Route path="/checkout" element={<CheckoutPage />} />
          <Route path="/orders/:orderNumber/placed" element={<OrderPlacedPage />} />
        </Routes>
      </CartProvider>,
      { route: '/checkout' },
    )

    expect(await screen.findByText('Craiova International Airport')).toBeInTheDocument()
    await userEvent.click(screen.getByLabelText(/Craiova International Airport/))
    expect(await screen.findByText('360 lei')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Place order' }))

    expect(await screen.findByText('AR-2027-123456')).toBeInTheDocument()
    expect(screen.getByText('Awaiting payment')).toBeInTheDocument()
  })
})
