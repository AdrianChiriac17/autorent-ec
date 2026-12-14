import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { CartPage } from './CartPage'

function renderCart() {
  return renderWithProviders(
    <Routes>
      <Route path="/cart" element={<CartPage />} />
    </Routes>,
    { route: '/cart' },
  )
}

describe('CartPage', () => {
  it('updates totals when toggling extras and handles removing cars down to empty state', async () => {
    renderCart()

    expect(screen.getByText(/2 cars\. One order can hold up to 3/)).toBeInTheDocument()
    expect(screen.getByText('1,504 lei')).toBeInTheDocument()

    // Toggle Roof box (+75 lei for 3 days) on the first cart item (Dacia Logan)
    const roofBoxCheckboxes = screen.getAllByLabelText(/Roof box/)
    await userEvent.click(roofBoxCheckboxes[0]!)
    expect(screen.getByText('1,579 lei')).toBeInTheDocument()

    // Remove both cars
    const removeButtons = screen.getAllByRole('button', { name: 'Remove' })
    await userEvent.click(removeButtons[0]!)
    await userEvent.click(screen.getByRole('button', { name: 'Remove' }))

    expect(screen.getByText('No cars yet. All three hooks are free.')).toBeInTheDocument()
    expect(screen.getByText('Your cart is empty.')).toBeInTheDocument()
  })
})
