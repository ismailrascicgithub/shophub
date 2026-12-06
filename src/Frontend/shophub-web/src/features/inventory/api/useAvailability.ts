import { useQuery } from '@tanstack/react-query'
import { inventoryApi } from './inventoryApi'

export function useAvailability(
  productId: string,
) {
  return useQuery({
    queryKey: [
      'inventory',
      'availability',
      productId,
    ],

    queryFn: ({ signal }) =>
      inventoryApi.getAvailability(
        productId,
        signal,
      ),

    enabled: Boolean(productId),

    staleTime: 10_000,
  })
}