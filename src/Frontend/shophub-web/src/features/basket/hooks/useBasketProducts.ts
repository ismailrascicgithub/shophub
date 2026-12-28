import { inventoryApi } from '../../inventory/api/inventoryApi'
import { useQueries } from '@tanstack/react-query'

import { catalogApi }
  from '../../catalog/api/catalogApi'

import { catalogKeys }
  from '../../catalog/api/catalogKeys'

import type {
  BasketItem,
} from '../types/basket.types'

export function useBasketProducts(
  items: BasketItem[],
) {
  const queries = useQueries({
    queries: items.map((item) => ({
      queryKey:
        catalogKeys.productDetails(item.productId),

      queryFn: ({ signal }) =>
        catalogApi.getProduct(
          item.productId,
          signal,
        ),

      staleTime: 30_000,
    })),
  })

  const stock = useQueries({
    queries: items.map(({ productId }) => ({
      queryKey: ['inventory', 'availability', productId],
      queryFn: ({ signal }) => inventoryApi.getAvailability(productId, signal),
      staleTime: 0,
      refetchInterval: 30_000,
      retry: 1,
    })),
  })

  const lines = items.map((item, index) => ({
    item,
    available: stock[index].isSuccess ? stock[index].data?.availableQuantity : undefined,
    product: queries[index]?.data,
    error: queries[index]?.error,
    isPending: queries[index]?.isPending ?? true,
  }))

  const isPending = stock.some(query => query.isPending) || queries.some(
    (query) => query.isPending,
  )

  const hasUnavailableProducts = lines.some(
    (line) =>
      !line.product ||
      !line.product.isActive ||
      line.available == null ||
      line.item.quantity > line.available ||
      Boolean(line.error),
  )

  const totalQuantity = items.reduce(
    (total, item) => total + item.quantity,
    0,
  )

  const estimatedTotalInCents = lines.reduce(
    (total, line) =>
      total +
      Math.round((line.product?.price ?? 0) * 100) *
        line.item.quantity,
    0,
  )

  return {
    lines,
    isPending,
    hasUnavailableProducts,
    totalQuantity,

    estimatedTotal:
      estimatedTotalInCents / 100,
  }
}