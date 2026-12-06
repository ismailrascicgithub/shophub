import { useQuery } from '@tanstack/react-query'

import { useAuth } from '../../../auth/useAuth'

import { ordersApi } from '../api/ordersApi'
import { orderKeys } from '../api/orderKeys'

import {
  isTerminalOrderStatus,
} from '../types/orderStatus'

export function useOrders() {
  const auth = useAuth()

  const userId = auth.user?.id ?? ''

  return useQuery({
    queryKey: orderKeys.list(userId),

    queryFn: ({ signal }) =>
      ordersApi.getOrders(signal),

    enabled:
      auth.isInitialized &&
      auth.isAuthenticated &&
      Boolean(userId),

    staleTime: 10_000,

    refetchOnWindowFocus: true,

    refetchInterval: (query) => {
      if (query.state.status === 'error') {
        return false
      }

      const orders = query.state.data

      if (!Array.isArray(orders)) {
        return false
      }

      return orders.some(
        (order) =>
          !isTerminalOrderStatus(order.status),
      )
        ? 10_000
        : false
    },

    refetchIntervalInBackground: false,
  })
}