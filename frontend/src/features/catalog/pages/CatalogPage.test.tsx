import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { CatalogPage } from './CatalogPage'

const brands = [
  { id: 1, name: 'Dacia', modelCount: 6 },
  { id: 2, name: 'Renault', modelCount: 6 },
]

const features = [
  { id: 1, name: '1.0 TCe 90 HP', featureGroup: 'Engine', uniquePerCar: true },
  { id: 2, name: 'Automatic', featureGroup: 'Transmission', uniquePerCar: true },
  { id: 3, name: 'Heated seats', featureGroup: 'Comfort', uniquePerCar: false },
]

const modelsPage = {
  items: [
    {
      id: 1,
      brandId: 1,
      brandName: 'Dacia',
      name: 'Logan',
      modelYear: 2024,
      seats: 5,
      basePricePerDay: 150,
      minDailyRate: 155,
      description: 'Practical saloon',
      primaryImageUrl: '/images/cars/logan.png',
      totalCarCount: 2,
      availableCarCount: 2,
      averageRating: null,
      reviewCount: 0,
    },
  ],
  page: 1,
  pageSize: 12,
  totalCount: 1,
  totalPages: 1,
}

function renderCatalog(route = '/catalog') {
  return renderWithProviders(
    <Routes>
      <Route path="/catalog" element={<CatalogPage />} />
      <Route path="/brands/:brandId" element={<CatalogPage />} />
    </Routes>,
    { route },
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('CatalogPage', () => {
  it('renders models from the API and shows a clear empty state when search finds nothing', async () => {
    const fetchMock = vi.fn((input: RequestInfo | URL) => {
      const url = String(input)
      if (url.includes('/car-brands')) return Promise.resolve(jsonResponse(200, brands))
      if (url.includes('/feature-definitions')) return Promise.resolve(jsonResponse(200, features))
      if (url.includes('search=nonexistent')) {
        return Promise.resolve(
          jsonResponse(200, { items: [], page: 1, pageSize: 12, totalCount: 0, totalPages: 0 }),
        )
      }
      return Promise.resolve(jsonResponse(200, modelsPage))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderCatalog()

    expect(await screen.findByText('Dacia Logan')).toBeInTheDocument()
    expect(screen.getByText('155')).toBeInTheDocument()

    const searchInput = screen.getByLabelText('Search by model')
    await userEvent.type(searchInput, 'nonexistent')

    await waitFor(
      () => {
        expect(screen.getByText('No matching cars found')).toBeInTheDocument()
      },
      { timeout: 2000 },
    )
    expect(screen.getByRole('button', { name: 'Reset search & filters' })).toBeInTheDocument()
  })
})
