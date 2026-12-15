import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { AdminReviewsPage } from './AdminReviewsPage'

const adminProfile = {
  id: 1,
  email: 'admin@autorent.local',
  fullName: 'AutoRent Admin',
  phone: null,
  isAdmin: true,
  addressLine: null,
  city: null,
  county: null,
  postalCode: null,
  country: null,
}

const sampleReviews = {
  items: [
    {
      id: 12,
      carModelId: 1,
      brandName: 'Dacia',
      modelName: 'Logan',
      userId: 2,
      authorName: 'Ana Popescu',
      authorEmail: 'ana@autorent.local',
      bookingReference: 'BK-SD001001',
      rating: 5,
      comment: 'Great value for Craiova.',
      isHidden: false,
      rentalEndDate: '2026-12-01T10:00:00Z',
    },
  ],
  page: 1,
  pageSize: 20,
  totalCount: 1,
  totalPages: 1,
}

afterEach(() => {
  vi.unstubAllGlobals()
  tokenStorage.clear()
})

describe('AdminReviewsPage', () => {
  it('loads reviews and toggles visibility via PATCH', async () => {
    tokenStorage.set('admin-token')
    const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input)
      if (url.includes('/auth/me')) return Promise.resolve(jsonResponse(200, adminProfile))
      if (url.includes('/admin/reviews/12/visibility') && init?.method === 'PATCH') {
        return Promise.resolve(jsonResponse(200, { ...sampleReviews.items[0], isHidden: true }))
      }
      if (url.includes('/admin/reviews')) return Promise.resolve(jsonResponse(200, sampleReviews))
      return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderWithProviders(
      <Routes>
        <Route path="/admin/reviews" element={<AdminReviewsPage />} />
      </Routes>,
      { route: '/admin/reviews' },
    )

    expect(await screen.findByText('Great value for Craiova.')).toBeInTheDocument()
    expect(screen.getByText('Visible', { selector: 'span.chip' })).toBeInTheDocument()

    const hideSwitch = screen.getByRole('switch', { name: 'Hide review 12' })
    await userEvent.click(hideSwitch)

    await waitFor(() => {
      expect(screen.getByText('Hidden', { selector: 'span.chip' })).toBeInTheDocument()
    })
  })
})
