import { useQuery } from '@tanstack/react-query'

import { useAuth } from '../../../auth/useAuth'

import { paymentApi } from './paymentApi'

export function usePayment(
  orderId: string,
  enabled: boolean,
  pollingEnabled: boolean,
) {
  const auth = useAuth()

  const userId = auth.user?.id ?? ''

  return useQuery({
    queryKey: [
      'payments',
      userId,
      orderId,
    ],

    queryFn: ({ signal }) =>
      paymentApi.getPayment(orderId, signal),

    enabled:
      auth.isAuthenticated &&
      Boolean(userId) &&
      Boolean(orderId) &&
      enabled,

    staleTime: 0,

    refetchInterval: (query) =>
      pollingEnabled &&
      query.state.status !== 'error'
        ? 3_000
        : false,

    refetchIntervalInBackground: false,
  })
}