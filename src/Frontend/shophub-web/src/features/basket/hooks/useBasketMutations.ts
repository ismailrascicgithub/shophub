import {
  useMutation,
  useQueryClient,
} from '@tanstack/react-query'

import { useAuth } from '../../../auth/useAuth'
import { basketApi } from '../api/basketApi'
import { basketKeys } from '../api/basketKeys'

export function useBasketMutations() {
  const auth = useAuth()
  const queryClient = useQueryClient()

  const userId = auth.user?.id ?? ''

  async function invalidateBasket() {
    await queryClient.invalidateQueries({
      queryKey: basketKeys.current(userId),
    })
  }

  const refreshStock = () => queryClient.invalidateQueries({ queryKey: ['inventory', 'availability'] })

  const addItem = useMutation({
    mutationFn: basketApi.addItem,
    onError: refreshStock,
    onSuccess: invalidateBasket,
    retry: false,
  })

  const updateItem = useMutation({
    onError: refreshStock,
    mutationFn: ({
      productId,
      quantity,
    }: {
      productId: string
      quantity: number
    }) =>
      basketApi.updateItem(productId, {
        quantity,
      }),

    onSuccess: invalidateBasket,
    retry: false,
  })

  const removeItem = useMutation({
    mutationFn: basketApi.removeItem,
    onSuccess: invalidateBasket,
    retry: false,
  })

  const clearBasket = useMutation({
    mutationFn: basketApi.clearBasket,
    onSuccess: invalidateBasket,
    retry: false,
  })

  return {
    addItem,
    updateItem,
    removeItem,
    clearBasket,

    isPending:
      addItem.isPending ||
      updateItem.isPending ||
      removeItem.isPending ||
      clearBasket.isPending,
  }
}