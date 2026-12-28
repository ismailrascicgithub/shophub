import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { expect, it, vi } from 'vitest'
import { AuthContext } from '../src/auth/AuthContext'
import { ProtectedRoute } from '../src/auth/ProtectedRoute'
import { RequireAdmin } from '../src/features/admin/routes/RequireAdmin'
import type { Role } from '../src/auth/auth.types'

function visit(role?: Role, admin = false) {
  const login = vi.fn()
  render(
    <AuthContext.Provider value={{
      isInitialized: true, isAuthenticated: !!role, user: null,
      error: null, login, logout: vi.fn(), register: vi.fn(), hasRole: required => required === role,
    }}>
      <MemoryRouter initialEntries={['/basket?source=order#items']}>
        <Routes>
          <Route element={admin ? <RequireAdmin /> : <ProtectedRoute requiredRole="Customer" />}>
            <Route path="/basket" element={<p>Private content</p>} />
          </Route>
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
  return login
}

it('returns a guest to the complete original URL after sign-in', async () => {
  const login = visit()
  expect(screen.queryByText('Private content')).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))
  expect(login).toHaveBeenCalledWith('/basket?source=order#items')
})

it('blocks customers from the administration panel', () => {
  visit('Customer', true)
  expect(screen.getByRole('alert')).toHaveTextContent(/do not have permission/)
  expect(screen.queryByText('Private content')).not.toBeInTheDocument()
})

it('renders the protected outlet for an administrator', () => {
  visit('Admin', true)
  expect(screen.getByText('Private content')).toBeVisible()
})
