import {
  keepPreviousData,
  useQuery,
} from '@tanstack/react-query'

import { catalogApi } from '../api/catalogApi'
import { catalogKeys } from '../api/catalogKeys'

import type {
  ProductFilters,
} from '../types/catalog.types'

export function useCategories() {
  return useQuery({
    queryKey: catalogKeys.categories(),

    queryFn: ({ signal }) =>
      catalogApi.getCategories(signal),

    staleTime: 5 * 60_000,
  })
}

export function useProducts(
  filters: ProductFilters,
) {
  return useQuery({
    queryKey: catalogKeys.productList(filters),

    queryFn: ({ signal }) =>
      catalogApi.getProducts(filters, signal),

    placeholderData: keepPreviousData,
  })
}

export function useProduct(productId: string) {
  return useQuery({
    queryKey: catalogKeys.productDetails(productId),

    queryFn: ({ signal }) =>
      catalogApi.getProduct(productId, signal),

    enabled: Boolean(productId),
  })
}