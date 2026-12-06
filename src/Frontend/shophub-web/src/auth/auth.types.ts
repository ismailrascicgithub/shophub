export const roles = {
  customer: 'Customer',
  admin: 'Admin',
} as const

export type Role =
  (typeof roles)[keyof typeof roles]

export interface AuthUser {
  id: string
  username: string
  firstName: string
  lastName: string
  email: string
  roles: string[]
}

export interface AuthContextValue {
  isInitialized: boolean
  isAuthenticated: boolean
  user: AuthUser | null
  error: string | null

  login: (returnTo?: string) => Promise<void>
  register: () => Promise<void>
  logout: () => Promise<void>
  hasRole: (role: Role) => boolean
}