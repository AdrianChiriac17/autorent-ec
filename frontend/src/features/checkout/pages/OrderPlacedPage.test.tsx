import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import type { OrderDetail } from '../../orders/types'
import { paymentsApi } from '../api/paymentsApi'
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

const unpaidOrder: OrderDetail = {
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

const paidOrder: OrderDetail = {
  ...unpaidOrder,
  status: 'Paid',
  paymentStatus: 'Paid',
  items: [
    {
      ...unpaidOrder.items[0]!,
      bookingReference: 'BK-ABCDEF1234',
      reservationStatus: 'Confirmed',
    },
  ],
}

afterEach(() => {
  tokenStorage.clear()
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

describe('OrderPlacedPage', () => {
  it('starts a Stripe Checkout session and redirects when clicking Pay with Stripe', async () => {
    tokenStorage.set('token-123')
    const redirectSpy = vi.spyOn(paymentsApi, 'redirectToCheckout').mockImplementation(() => {})

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string, init?: RequestInit) => {
        const method = init?.method ?? 'GET'
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, user))
        if (input.includes('/orders/by-number/AR-2027-123456')) {
          return Promise.resolve(jsonResponse(200, unpaidOrder))
        }
        if (input.endsWith('/payments/checkout') && method === 'POST') {
          expect(JSON.parse(String(init?.body ?? '{}'))).toEqual({ orderId: 42 })
          return Promise.resolve(
            jsonResponse(200, {
              paymentId: 7,
              orderId: 42,
              orderNumber: 'AR-2027-123456',
              stripeSessionId: 'cs_test_123',
              checkoutUrl: 'https://checkout.stripe.com/c/pay/cs_test_123',
              holdExpiresAt: '2027-05-01T10:15:00Z',
            }),
          )
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <Routes>
        <Route path="/orders/:orderNumber/placed" element={<OrderPlacedPage />} />
      </Routes>,
      { route: '/orders/AR-2027-123456/placed' },
    )

    const payBtn = await screen.findByRole('button', { name: 'Pay 360 lei with Stripe' })
    await userEvent.click(payBtn)

    await waitFor(() => {
      expect(redirectSpy).toHaveBeenCalledWith('https://checkout.stripe.com/c/pay/cs_test_123')
    })
  })

  it('shows cancelled notice and retry button on ?payment=cancelled', async () => {
    tokenStorage.set('token-123')

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string) => {
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, user))
        if (input.includes('/orders/by-number/AR-2027-123456')) {
          return Promise.resolve(jsonResponse(200, unpaidOrder))
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <Routes>
        <Route path="/orders/:orderNumber/placed" element={<OrderPlacedPage />} />
      </Routes>,
      { route: '/orders/AR-2027-123456/placed?payment=cancelled' },
    )

    expect(await screen.findByText(/Payment was cancelled in Stripe/i)).toBeInTheDocument()
    expect(screen.getByText('Awaiting payment')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Retry payment (360 lei) with Stripe' })).toBeEnabled()
  })

  it('never marks Paid from ?payment=success alone until backend returns paymentStatus Paid', async () => {
    tokenStorage.set('token-123')
    let orderFetchCount = 0

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string) => {
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, user))
        if (input.includes('/orders/by-number/AR-2027-123456')) {
          orderFetchCount += 1
          return Promise.resolve(jsonResponse(200, orderFetchCount === 1 ? unpaidOrder : paidOrder))
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <Routes>
        <Route path="/orders/:orderNumber/placed" element={<OrderPlacedPage />} />
      </Routes>,
      { route: '/orders/AR-2027-123456/placed?payment=success' },
    )

    // Initially still Unpaid despite ?payment=success
    expect(await screen.findByText(/waiting for verified server-side webhook confirmation/i)).toBeInTheDocument()
    expect(screen.getByText('Awaiting payment')).toBeInTheDocument()

    // Clicking refresh fetches the webhook-confirmed Paid order
    await userEvent.click(screen.getByRole('button', { name: 'Refresh payment status' }))
    expect(await screen.findByText('Paid. Your keys are waiting.')).toBeInTheDocument()
    expect(screen.getByText(/BK-ABCDEF1234/)).toBeInTheDocument()
  })

  it('displays inline error when checkout start fails due to car unavailability', async () => {
    tokenStorage.set('token-123')

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string, init?: RequestInit) => {
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, user))
        if (input.includes('/orders/by-number/AR-2027-123456')) {
          return Promise.resolve(jsonResponse(200, unpaidOrder))
        }
        if (input.endsWith('/payments/checkout') && init?.method === 'POST') {
          return Promise.resolve(
            jsonResponse(409, {
              status: 409,
              code: 'availability.car_unavailable',
              title: 'One or more selected cars are no longer available for the requested dates.',
            }),
          )
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <Routes>
        <Route path="/orders/:orderNumber/placed" element={<OrderPlacedPage />} />
      </Routes>,
      { route: '/orders/AR-2027-123456/placed' },
    )

    await userEvent.click(await screen.findByRole('button', { name: 'Pay 360 lei with Stripe' }))

    expect(
      await screen.findByText('One or more selected cars are no longer available for the requested dates.'),
    ).toBeInTheDocument()
  })
})
