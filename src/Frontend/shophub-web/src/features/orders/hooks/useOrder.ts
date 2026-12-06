import { useQuery } from '@tanstack/react-query'

import { useAuth } from '../../../auth/useAuth'

import { ordersApi } from '../api/ordersApi'
import { orderKeys } from '../api/orderKeys'

import {
  isTerminalOrderStatus,
} from '../types/orderStatus'

export function useOrder(
  orderId: string,
  pollingEnabled = true,
) {
  const auth = useAuth()

  const userId = auth.user?.id ?? ''

  return useQuery({
    queryKey:
      orderKeys.details(userId, orderId),

    queryFn: ({ signal }) =>
      ordersApi.getOrder(orderId, signal),

    enabled:
      auth.isAuthenticated &&
      Boolean(userId) &&
      Boolean(orderId),

    staleTime: 0,

    refetchOnWindowFocus: true,

    refetchInterval: (query) => {
      if (
        !pollingEnabled ||
        query.state.status === 'error'
      ) {
        return false
      }

      const order = query.state.data

      if (
        order &&
        isTerminalOrderStatus(order.status)
      ) {
        return false
      }

      return 2_000
    },

    refetchIntervalInBackground: false,
  })
}