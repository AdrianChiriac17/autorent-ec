import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStorage } from '../../../lib/tokenStorage'
import { jsonResponse, renderWithProviders } from '../../../test/renderWithProviders'
import type { AdminCar, AdminCarModel } from '../types'
import { AdminFleetPage } from './AdminFleetPage'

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

const model: AdminCarModel = {
  id: 1,
  carBrandId: 1,
  brandName: 'Dacia',
  name: 'Logan',
  modelYear: 2024,
  seats: 5,
  basePricePerDay: 150,
  description: 'Reliable city saloon.',
  isActive: true,
  carCount: 1,
  images: [{ id: 10, imageUrl: '/images/cars/logan.png', sortOrder: 0, isPrimary: true }],
  features: [
    {
      carFeatureId: 100,
      featureDefinitionId: 1,
      name: '1.0 TCe 90 HP',
      featureGroup: 'Engine',
      uniquePerCar: true,
      extraPricePerDay: 0,
    },
  ],
}

const car: AdminCar = {
  id: 5,
  carModelId: 1,
  brandName: 'Dacia',
  modelName: 'Logan',
  modelYear: 2024,
  vin: 'UU1LOGAN024000001',
  licensePlate: 'DJ-01-ARC',
  status: 'Available',
  isActive: true,
  dailyRate: 150,
  features: [
    {
      carFeatureId: 100,
      featureDefinitionId: 1,
      name: '1.0 TCe 90 HP',
      featureGroup: 'Engine',
      extraPricePerDay: 0,
    },
  ],
  upcomingMaintenanceCount: 0,
}

afterEach(() => {
  tokenStorage.clear()
  vi.unstubAllGlobals()
})

describe('AdminFleetPage', () => {
  it('loads real fleet data, updates car status, and uploads a model photo via FormData', async () => {
    tokenStorage.set('admin-token')
    let uploadedFormData = false

    vi.stubGlobal(
      'fetch',
      vi.fn().mockImplementation((input: string, init?: RequestInit) => {
        const method = init?.method ?? 'GET'
        if (input.endsWith('/auth/me')) return Promise.resolve(jsonResponse(200, adminUser))
        if (input.endsWith('/admin/car-brands')) {
          return Promise.resolve(jsonResponse(200, [{ id: 1, name: 'Dacia', modelCount: 1 }]))
        }
        if (input.endsWith('/feature-definitions')) {
          return Promise.resolve(
            jsonResponse(200, [{ id: 1, name: '1.0 TCe 90 HP', featureGroup: 'Engine', uniquePerCar: true }]),
          )
        }
        if (input.endsWith('/admin/car-models') && method === 'GET') {
          return Promise.resolve(jsonResponse(200, [model]))
        }
        if (input.endsWith('/admin/cars') && method === 'GET') {
          return Promise.resolve(jsonResponse(200, [car]))
        }
        if (input.endsWith('/admin/extra-options') && method === 'GET') {
          return Promise.resolve(jsonResponse(200, []))
        }
        if (input.endsWith('/admin/cars/5/status') && method === 'PATCH') {
          return Promise.resolve(jsonResponse(200, { ...car, status: 'InMaintenance' }))
        }
        if (input.endsWith('/admin/car-models/1/images') && method === 'POST') {
          uploadedFormData = init?.body instanceof FormData
          return Promise.resolve(
            jsonResponse(201, {
              id: 11,
              imageUrl: 'https://example.supabase.co/storage/v1/object/public/car-images/models/1/abc.png',
              sortOrder: 1,
              isPrimary: false,
            }),
          )
        }
        return Promise.resolve(jsonResponse(404, { title: 'Not found' }))
      }),
    )

    renderWithProviders(
      <Routes>
        <Route path="/admin/fleet" element={<AdminFleetPage />} />
      </Routes>,
      { route: '/admin/fleet' },
    )

    expect(await screen.findByText('DJ-01-ARC')).toBeInTheDocument()

    // Quick status change on physical car
    const statusSelect = screen.getByLabelText('Status of DJ-01-ARC')
    await userEvent.selectOptions(statusSelect, 'InMaintenance')
    await waitFor(() => {
      expect(statusSelect).toHaveValue('InMaintenance')
    })

    // Switch to Models tab, open Edit & photos, and upload a PNG file
    await userEvent.click(screen.getByRole('button', { name: 'Models (1)' }))
    await userEvent.click(screen.getByRole('button', { name: 'Edit & photos' }))
    expect(await screen.findByText('Model photos (1)')).toBeInTheDocument()

    const fileInput = screen.getByLabelText('Choose model image')
    const file = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'logan.png', { type: 'image/png' })
    await userEvent.upload(fileInput, file)
    await userEvent.click(screen.getByRole('button', { name: 'Upload photo' }))

    expect(await screen.findByText('Model photos (2)')).toBeInTheDocument()
    expect(uploadedFormData).toBe(true)
  })
})
