import { apiClient } from '../../../api/apiClient'

import type {
  AddBasketItemRequest,
  Basket,
  UpdateBasketItemRequest,
} from '../types/basket.types'

export const basketApi = {
  getBasket(signal?: AbortSignal) {
    return apiClient.get<Basket>(
      '/api/basket',
      { signal },
    )
  },

  addItem(request: AddBasketItemRequest) {
    return apiClient.post<unknown>(
      '/api/basket/items',
      request,
    )
  },

  updateItem(
    productId: string,
    request: UpdateBasketItemRequest,
  ) {
    return apiClient.put<unknown>(
      `/api/basket/items/${encodeURIComponent(productId)}`,
      request,
    )
  },

  removeItem(productId: string) {
    return apiClient.delete(
      `/api/basket/items/${encodeURIComponent(productId)}`,
    )
  },

  clearBasket() {
    return apiClient.delete('/api/basket')
  },
}