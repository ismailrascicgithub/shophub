import { useQuery } from '@tanstack/react-query'

import { useAuth } from '../../../auth/useAuth'
import { roles } from '../../../auth/auth.types'

import { basketApi } from '../api/basketApi'
import { basketKeys } from '../api/basketKeys'

export function useBasket() {
  const auth = useAuth()

  const userId = auth.user?.id ?? ''

  return useQuery({
    queryKey: basketKeys.current(userId),

    queryFn: ({ signal }) =>
      basketApi.getBasket(signal),

    enabled:
      auth.isInitialized &&
      auth.isAuthenticated &&
      auth.hasRole(roles.customer) &&
      Boolean(userId),

    staleTime: 5_000,

    refetchOnWindowFocus: true,
  })
}