import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import { ModelPage } from './ModelPage'

const modelDetail = {
  id: 1,
  brandId: 1,
  brandName: 'Dacia',
  name: 'Logan',
  modelYear: 2024,
  seats: 5,
  basePricePerDay: 150,
  description: 'Practical saloon.',
  images: [
    { id: 10, imageUrl: '/images/cars/logan.png', sortOrder: 0, isPrimary: true },
    { id: 11, imageUrl: '/images/cars/logan-side.png', sortOrder: 1, isPrimary: false },
  ],
  availableFeatures: [
    {
      carFeatureId: 100,
      featureDefinitionId: 1,
      name: '1.0 TCe 90 HP',
      featureGroup: 'Engine',
      uniquePerCar: true,
      extraPricePerDay: 0,
    },
    {
      carFeatureId: 101,
      featureDefinitionId: 3,
      name: 'Manual',
      featureGroup: 'Transmission',
      uniquePerCar: true,
      extraPricePerDay: 0,
    },
    {
      carFeatureId: 102,
      featureDefinitionId: 4,
      name: 'Automatic',
      featureGroup: 'Transmission',
      uniquePerCar: true,
      extraPricePerDay: 25,
    },
    {
      carFeatureId: 103,
      featureDefinitionId: 5,
      name: 'Heated seats',
      featureGroup: 'Comfort',
      uniquePerCar: false,
      extraPricePerDay: 10,
    },
  ],
  totalCarCount: 2,
  availableCarCount: 1,
  averageRating: null,
  reviewCount: 0,
}

const featureDefinitions = [
  { id: 1, name: '1.0 TCe 90 HP', featureGroup: 'Engine', uniquePerCar: true },
  { id: 3, name: 'Manual', featureGroup: 'Transmission', uniquePerCar: true },
  { id: 4, name: 'Automatic', featureGroup: 'Transmission', uniquePerCar: true },
  { id: 5, name: 'Heated seats', featureGroup: 'Comfort', uniquePerCar: false },
]

const allCars = [
  {
    id: 11,
    carModelId: 1,
    brandName: 'Dacia',
    modelName: 'Logan',
    modelYear: 2024,
    seats: 5,
    licensePlate: 'DJ-01-ARC',
    status: 'Available',
    basePricePerDay: 150,
    dailyRate: 150,
    isAvailable: true,
    primaryImageUrl: '/images/cars/logan.png',
    features: [
      {
        carFeatureId: 100,
        featureDefinitionId: 1,
        name: '1.0 TCe 90 HP',
        featureGroup: 'Engine',
        uniquePerCar: true,
        extraPricePerDay: 0,
      },
      {
        carFeatureId: 101,
        featureDefinitionId: 3,
        name: 'Manual',
        featureGroup: 'Transmission',
        uniquePerCar: true,
        extraPricePerDay: 0,
      },
    ],
  },
  {
    id: 12,
    carModelId: 1,
    brandName: 'Dacia',
    modelName: 'Logan',
    modelYear: 2024,
    seats: 5,
    licensePlate: 'DJ-02-ARC',
    status: 'Available',
    basePricePerDay: 150,
    dailyRate: 185,
    isAvailable: false,
    primaryImageUrl: '/images/cars/logan.png',
    features: [
      {
        carFeatureId: 102,
        featureDefinitionId: 4,
        name: 'Automatic',
        featureGroup: 'Transmission',
        uniquePerCar: true,
        extraPricePerDay: 25,
      },
      {
        carFeatureId: 103,
        featureDefinitionId: 5,
        name: 'Heated seats',
        featureGroup: 'Comfort',
        uniquePerCar: false,
        extraPricePerDay: 10,
      },
    ],
  },
]

function renderModel() {
  return renderWithProviders(
    <Routes>
      <Route path="/models/:id" element={<ModelPage />} />
    </Routes>,
    { route: '/models/1' },
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('ModelPage', () => {
  it('filters concrete cars via global FeatureDefinitions and disables unavailable units', async () => {
    const fetchMock = vi.fn((input: RequestInfo | URL) => {
      const url = String(input)
      if (url.includes('/car-models/1')) return Promise.resolve(jsonResponse(200, modelDetail))
      if (url.includes('/feature-definitions')) return Promise.resolve(jsonResponse(200, featureDefinitions))
      if (url.includes('/cars?') && url.includes('featureIds=4')) {
        return Promise.resolve(jsonResponse(200, [allCars[1]]))
      }
      return Promise.resolve(jsonResponse(200, allCars))
    })
    vi.stubGlobal('fetch', fetchMock)

    renderModel()

    expect(await screen.findAllByText('DJ-01-ARC')).not.toHaveLength(0)
    expect(screen.getAllByText('DJ-02-ARC')).not.toHaveLength(0)

    // Unavailable car has a disabled button, while available car has a Select car link
    expect(screen.getByRole('button', { name: 'Unavailable' })).toBeDisabled()
    expect(screen.getByRole('link', { name: 'Select car' })).toHaveAttribute('href', '/cars/11')

    // Transmission is exclusive (radio), Comfort is non-exclusive (checkbox)
    const automaticRadio = screen.getByRole('radio', { name: 'Automatic' })
    const heatedSeatsCheckbox = screen.getByRole('checkbox', { name: 'Heated seats' })
    expect(automaticRadio).toBeInTheDocument()
    expect(heatedSeatsCheckbox).toBeInTheDocument()

    await userEvent.click(automaticRadio)

    await waitFor(() => {
      expect(fetchMock).toHaveBeenCalledWith(expect.stringContaining('featureIds=4'), expect.anything())
    })
    expect(screen.queryByText('DJ-01-ARC')).not.toBeInTheDocument()
    expect(screen.getAllByText('DJ-02-ARC')).not.toHaveLength(0)
  })
})
