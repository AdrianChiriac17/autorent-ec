import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import type { AdminOrderSummary } from '../types'
import { AdminOrdersPage } from './AdminOrdersPage'

const adminUser = {
  id: 1,
  email: 'admin@autorent.local',
  fullName: 'AutoRent Admin',
  phone: null,
  isAdmin: true,
  addressLine: null,
  city: 'Craiova',
  county: 'Dolj',
  postalCode: null,
  country: 'Romania',
}

const paidOrder: AdminOrderSummary = {
  id: 10,
  orderNumber: 'AR-2026-100001',
  userId: 2,
  customerName: 'Ana Popescu',
  customerEmail: 'ana.popescu@autorent.local',
  status: 'Paid',
  paymentStatus: 'Paid',
  totalAmount: 410,
  currency: 'RON',
  pickupLocationName: 'AutoRent office',
  createdAt: '2026-12-10T10:00:00Z',
  allowedNextStatuses: ['Shipped', 'Cancelled'],
  items: [
    {
      id: 100,
      carId: 1,
      licensePlate: 'DJ-01-ARC',
      description: 'Dacia Logan 2024 (DJ-01-ARC)',
      startDate: '2026-12-16T08:00:00Z',
      endDate: '2026-12-18T08:00:00Z',
      lineTotal: 410,
      bookingReference: 'BK-1234567890',
      reservationStatus: 'Confirmed',
    },
  ],
}

const shippedOrder: AdminOrderSummary = {
  ...paidOrder,
  status: 'Shipped',
  allowedNextStatuses: ['Delivered'],
  items: [{ ...paidOrder.items[0]!, reservationStatus: 'Active' }],
}

afterEach(() => {
  tokenStorage.clear()
  vi.unstubAllGlobals()
})

describe('AdminOrdersPage', () => {
  it('loads orders from the API and updates order status via PATCH', async () => {
    tokenStorage.set('admin-token')

    const fetchMock = vi.fn().mockImplementation((input: string, init?: RequestInit) => {
      const method = init?.method ?? 'GET'
      if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, adminUser))
      if (input.includes('/admin/orders') && method === 'GET') {
        return Promise.resolve(
          jsonResponse(200, {
            items: [paidOrder],
            page: 1,
            pageSize: 20,
            totalCount: 1,
            totalPages: 1,
          }),
        )
      }
      if (input.endsWith('/admin/orders/10/status') && method === 'PATCH') {
        expect(JSON.parse(String(init?.body ?? '{}'))).toEqual({ status: 'Shipped' })
        return Promise.resolve(jsonResponse(200, shippedOrder))
      }
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderWithProviders(
      <Routes>
        <Route path="/admin/orders" element={<AdminOrdersPage />} />
      </Routes>,
      { route: '/admin/orders' },
    )

    expect(await screen.findByText('AR-2026-100001')).toBeInTheDocument()
    expect(screen.getByText('Ana Popescu')).toBeInTheDocument()
    expect(screen.getByText('DJ-01-ARC')).toBeInTheDocument()

    const select = screen.getByLabelText('Status of order AR-2026-100001')
    await userEvent.selectOptions(select, 'Shipped')

    await waitFor(() => {
      expect(select).toHaveValue('Shipped')
    })
    expect(screen.getAllByText('Handed over').length).toBeGreaterThanOrEqual(2)
  })
})
