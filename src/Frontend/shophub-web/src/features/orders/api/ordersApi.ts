import { apiClient } from '../../../api/apiClient'

import type {
  CreateOrderRequest,
  CreateOrderResponse,
  Order,
  OrderSummary,
} from '../types/order.types'

export const ordersApi = {
  createOrder(request: CreateOrderRequest) {
    return apiClient.post<CreateOrderResponse>(
      '/api/orders',
      request,
    )
  },

  getOrders(signal?: AbortSignal) {
    return apiClient.get<OrderSummary[]>(
      '/api/orders',
      { signal },
    )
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