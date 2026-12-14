import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { CartProvider } from '../CartProvider'
import type { Cart } from '../types'
import { CartPage } from './CartPage'

const sampleUser = {
  id: 2,
  email: 'ana@autorent.local',
  fullName: 'Ana Popescu',
  phone: '+40 744 123 456',
  isAdmin: false,
  addressLine: 'Str. Unirii 1',
  city: 'Craiova',
  county: 'Dolj',
  postalCode: '200585',
  country: 'Romania',
}

const initialCart: Cart = {
  maxItems: 3,
  subtotal: 764,
  currency: 'RON',
  allAvailable: true,
  availableExtraOptions: [
    { id: 1, name: 'Child seat', price: 15, pricingType: 'PerDay' },
    { id: 2, name: 'Roof box', price: 25, pricingType: 'PerDay' },
  ],
  items: [
    {
      id: 10,
      carId: 2,
      carModelId: 1,
      brandName: 'Dacia',
      modelName: 'Logan',
      modelYear: 2024,
      licensePlate: 'DJ-02-ARC',
      imageUrl: null,
      startDate: '2027-05-10T10:00:00Z',
      endDate: '2027-05-13T10:00:00Z',
      rentalDays: 3,
      basePricePerDay: 150,
      dailyRate: 223,
      extrasTotal: 45,
      lineTotal: 764,
      isAvailable: true,
      unavailableReason: null,
      features: [{ carFeatureId: 1, name: 'Automatic', pricePerDay: 25 }],
      extraOptions: [{ extraOptionId: 1, name: 'Child seat', unitPrice: 15, pricingType: 'PerDay', totalPrice: 45 }],
    },
  ],
}

const cartWithRoofBox: Cart = {
  ...initialCart,
  subtotal: 839,
  items: [
    {
      ...initialCart.items[0]!,
      extrasTotal: 120,
      lineTotal: 839,
      extraOptions: [
        ...initialCart.items[0]!.extraOptions,
        { extraOptionId: 2, name: 'Roof box', unitPrice: 25, pricingType: 'PerDay', totalPrice: 75 },
      ],
    },
  ],
}

const emptyCart: Cart = {
  ...initialCart,
  subtotal: 0,
  items: [],
}

function renderCart() {
  return renderWithProviders(
    <CartProvider>
      <Routes>
        <Route path="/cart" element={<CartPage />} />
      </Routes>
    </CartProvider>,
    { route: '/cart' },
  )
}

afterEach(() => {
  tokenStorage.clear()
  vi.unstubAllGlobals()
})

describe('CartPage', () => {
  it('loads cart from the API, toggles extras and removes items to empty state', async () => {
    tokenStorage.set('token-123')
    let currentCart = initialCart

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string, init?: RequestInit) => {
        const method = init?.method ?? 'GET'
        if (input.endsWith('/auth/me')) {
          return Promise.resolve(jsonResponse(200, sampleUser))
        }
        if (input.endsWith('/cart') && method === 'GET') {
          return Promise.resolve(jsonResponse(200, currentCart))
        }
        if (input.endsWith('/cart/items/10') && method === 'PUT') {
          currentCart = cartWithRoofBox
          return Promise.resolve(jsonResponse(200, currentCart))
        }
        if (input.endsWith('/cart/items/10') && method === 'DELETE') {
          currentCart = emptyCart
          return Promise.resolve(new Response(null, { status: 204 }))
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderCart()

    expect(await screen.findByText(/1 car\. One order can hold up to 3/)).toBeInTheDocument()
    expect(screen.getAllByText('764 lei').length).toBeGreaterThan(0)

    await userEvent.click(screen.getByLabelText(/Roof box/))
    expect(await screen.findAllByText('839 lei')).not.toHaveLength(0)

    await userEvent.click(screen.getByRole('button', { name: 'Remove' }))
    expect(await screen.findByText('No cars yet. All three hooks are free.')).toBeInTheDocument()
    expect(screen.getByText('Your cart is empty.')).toBeInTheDocument()
  })

  it('prompts anonymous visitors to log in', async () => {
    renderCart()
    expect(await screen.findByText(/Log in to view your saved cart/)).toBeInTheDocument()
  })
})
