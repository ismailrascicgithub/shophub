import {
  useEffect,
  useState,
  type PropsWithChildren,
} from 'react'

import { useQueryClient } from '@tanstack/react-query'

import { AuthContext } from './AuthContext'
import { initializeKeycloak, keycloak } from './keycloak'
import type { AuthUser, Role } from './auth.types'

function readUser(): AuthUser | null {
  if (!keycloak.authenticated || !keycloak.tokenParsed) {
    return null
  }

  const claims = keycloak.tokenParsed

  return {
    id: claims.sub ?? '',
    username: claims.preferred_username ?? '',
    firstName: claims.given_name ?? '',
    lastName: claims.family_name ?? '',
    email: claims.email ?? '',
    roles: keycloak.realmAccess?.roles ?? [],
  }
}

function resolveReturnUrl(returnTo?: string): string {
  const target = new URL(
    returnTo ?? '/',
    window.location.origin,
  )

  if (target.origin !== window.location.origin) {
    return window.location.origin
  }

  return target.href
}

export function AuthProvider({
  children,
}: PropsWithChildren) {
  const queryClient = useQueryClient()

  const [isInitialized, setIsInitialized] =
    useState(false)

  const [user, setUser] =
    useState<AuthUser | null>(null)

  const [error, setError] =
    useState<string | null>(null)

  useEffect(() => {
    let active = true

    const synchronizeUser = () => {
      if (active) {
        setUser(readUser())
      }
    }

    keycloak.onAuthSuccess = synchronizeUser
    keycloak.onAuthRefreshSuccess = synchronizeUser

    keycloak.onAuthLogout = () => {
      queryClient.clear()
      synchronizeUser()
    }

    keycloak.onAuthRefreshError = () => {
      keycloak.clearToken()
      queryClient.clear()
      synchronizeUser()
    }

    keycloak.onTokenExpired = () => {
      void keycloak.updateToken(30).catch(() => {
        keycloak.clearToken()
      })
    }

    initializeKeycloak()
      .then(() => {
        if (!active) return

        synchronizeUser()
        setIsInitialized(true)
      })
      .catch(() => {
        if (!active) return

        setError(
          'Authentication service is unavailable.',
        )

        setIsInitialized(true)
      })

    return () => {
      active = false

      keycloak.onAuthSuccess = undefined
      keycloak.onAuthRefreshSuccess = undefined
      keycloak.onAuthLogout = undefined
      keycloak.onAuthRefreshError = undefined
      keycloak.onTokenExpired = undefined
    }
  }, [queryClient])

  async function login(returnTo?: string) {
    await keycloak.login({
      redirectUri: resolveReturnUrl(returnTo),
    })
  }

  async function register() {
    await keycloak.register({
      redirectUri: window.location.origin,
    })
  }

  async function logout() {
    await queryClient.cancelQueries()
    queryClient.clear()

    await keycloak.logout({
      redirectUri: window.location.origin,
    })
  }

  function hasRole(role: Role): boolean {
    return user?.roles.includes(role) ?? false
  }

  return (
    <AuthContext.Provider
      value={{
        isInitialized,
        isAuthenticated: user !== null,
        user,
        error,
        login,
        register,
        logout,
        hasRole,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}