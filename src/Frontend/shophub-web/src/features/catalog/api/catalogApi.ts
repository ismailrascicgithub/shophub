import { apiClient } from '../../../api/apiClient'

import type {
  Category,
  PagedResponse,
  Product,
  ProductFilters,
} from '../types/catalog.types'

export const catalogApi = {
  getCategories(signal?: AbortSignal) {
    return apiClient.get<Category[]>(
      '/api/categories',
      {
        authentication: 'none',
        signal,
      },
    )
  },

  getProducts(
    filters: ProductFilters,
    signal?: AbortSignal,
  ) {
    const parameters = new URLSearchParams({
      page: String(filters.page),
      pageSize: String(filters.pageSize),
    })

    if (filters.search.trim()) {
      parameters.set(
        'search',
        filters.search.trim(),
      )
    }

    if (filters.categoryId) {
      parameters.set(
        'categoryId',
        filters.categoryId,
      )
    }

    return apiClient.get<PagedResponse<Product>>(
      `/api/products?${parameters.toString()}`,
      {
        authentication: 'none',
        signal,
      },
    )
  },

  getProduct(
    productId: string,
    signal?: AbortSignal,
  ) {
    return apiClient.get<Product>(
      `/api/products/${encodeURIComponent(productId)}`,
      {
        authentication: 'none',
        signal,
      },
    )
  },
}