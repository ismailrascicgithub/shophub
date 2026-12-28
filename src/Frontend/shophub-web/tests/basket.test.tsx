import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { QuantitySelector } from '../src/features/basket/components/QuantitySelector'

it('prevents quantity changes beyond the available stock and below one', async () => {
  const change = vi.fn()
  const user = userEvent.setup()
  const { rerender } = render(<QuantitySelector value={1} max={2} onChange={change} />)
  const decrease = screen.getByRole('button', { name: 'Decrease quantity' })
  const increase = screen.getByRole('button', { name: 'Increase quantity' })
  expect(decrease).toBeDisabled()
  await user.click(increase)
  expect(change).toHaveBeenCalledWith(2)
  rerender(<QuantitySelector value={2} max={2} onChange={change} />)
  expect(increase).toBeDisabled()
  await user.click(decrease)
  expect(change).toHaveBeenLastCalledWith(1)
})

it('locks both buttons while a basket update is pending', () => {
  render(<QuantitySelector value={2} max={5} disabled onChange={vi.fn()} />)
  expect(screen.getByRole('button', { name: 'Increase quantity' })).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Decrease quantity' })).toBeDisabled()
})
