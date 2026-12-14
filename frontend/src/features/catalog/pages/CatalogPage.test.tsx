import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { CatalogPage } from './CatalogPage'

function renderCatalog(route = '/catalog') {
  return renderWithProviders(
    <Routes>
      <Route path="/catalog" element={<CatalogPage />} />
    </Routes>,
    { route },
  )
}

describe('CatalogPage', () => {
  it('filters models by search query and shows an empty state with clear button', async () => {
    renderCatalog()

    expect(screen.getByText('Dacia Logan')).toBeInTheDocument()
    const search = screen.getByLabelText('Search by model')
    await userEvent.type(search, 'Duster')

    expect(screen.getByText('Dacia Duster')).toBeInTheDocument()
    expect(screen.queryByText('Dacia Logan')).not.toBeInTheDocument()

    await userEvent.clear(search)
    await userEvent.type(search, 'NonExistentModel')

    expect(screen.getByText('No model matches these filters')).toBeInTheDocument()
    await userEvent.click(screen.getAllByRole('button', { name: 'Clear all filters' })[0]!)
    expect(screen.getByText('Dacia Logan')).toBeInTheDocument()
  })

  it('adds and removes feature filter pills', async () => {
    renderCatalog()

    await userEvent.click(screen.getByLabelText('Panoramic roof'))

    expect(screen.getByText('Volkswagen Golf 8')).toBeInTheDocument()
    expect(screen.queryByText('Dacia Logan')).not.toBeInTheDocument()

    const pill = screen.getByRole('button', { name: 'Panoramic roof' })
    await userEvent.click(pill)

    expect(screen.getByText('Dacia Logan')).toBeInTheDocument()
  })
})
