import { apiClient } from '../../../api/apiClient'

export interface ProductAvailability {
  productId: string
  availableQuantity: number
}

export const inventoryApi = {
  getAvailability(
    productId: string,
    signal?: AbortSignal,
  ) {
    return apiClient.get<ProductAvailability>(
      `/api/inventory/availability/${encodeURIComponent(productId)}`,
      {
        authentication: 'none',
        signal,
      },
    )
  },
}