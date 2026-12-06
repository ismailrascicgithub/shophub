import { apiClient } from '../../../api/apiClient'
import { ApiError } from '../../../api/ApiError'

import type { Payment } from './payment.types'

export const paymentApi = {
  async getPayment(
    orderId: string,
    signal?: AbortSignal,
  ): Promise<Payment | null> {
    try {
      return await apiClient.get<Payment>(
        `/api/payments/order/${encodeURIComponent(orderId)}`,
        { signal },
      )
    } catch (error) {
      if (
        error instanceof ApiError &&
        error.status === 404
      ) {
        return null
      }

      throw error
    }
  },
}