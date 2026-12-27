import { apiClient } from '../../../api/apiClient'

import type {
  CreateOrderRequest,
  CreateOrderResponse,
  Order,
  OrderSummary,
  OrdersResponse,
} from '../types/order.types'

export const ordersApi = {
  activeCheckouts(signal: AbortSignal) {
    return apiClient.get<Array<{
      orderId: string
      basketVersion: string | null
      awaitingPayment: boolean
      productIds: string[]
    }>>('/api/orders/active-checkouts', { signal })
  },

  createOrder(request: CreateOrderRequest) {
    return apiClient.post<CreateOrderResponse>(
      '/api/orders',
      request,
    )
  },

  async getOrders(
    signal?: AbortSignal,
  ): Promise<OrderSummary[]> {
    const response =
      await apiClient.get<OrdersResponse>(
        '/api/orders',
        { signal },
      )

    if (!Array.isArray(response.items)) {
      throw new Error(
        'Invalid orders response: expected an items array.',
      )
    }

    return response.items
  },

  getOrder(
    orderId: string,
    signal?: AbortSignal,
  ) {
    return apiClient.get<Order>(
      `/api/orders/${encodeURIComponent(orderId)}`,
      { signal },
    )
  },
}