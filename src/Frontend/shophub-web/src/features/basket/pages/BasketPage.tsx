import { useState } from 'react'

import {
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  LinearProgress,
  Stack,
  Typography,
} from '@mui/material'

import { useNavigate } from 'react-router-dom'

import { useBasket } from '../hooks/useBasket'

import { useBasketProducts }
  from '../hooks/useBasketProducts'

import { useBasketMutations }
  from '../hooks/useBasketMutations'

import { BasketItemCard }
  from '../components/BasketItemCard'

import { BasketSummary }
  from '../components/BasketSummary'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { EmptyState }
  from '../../../components/common/EmptyState'

export function BasketPage() {
  const navigate = useNavigate()

  const basketQuery = useBasket()
  const mutations = useBasketMutations()

  const [clearDialogOpen, setClearDialogOpen] =
    useState(false)

  const items = basketQuery.data?.items ?? []

  const products = useBasketProducts(items)

  const mutationError =
    mutations.updateItem.error ??
    mutations.removeItem.error ??
    mutations.clearBasket.error

  function resetMutationErrors() {
    mutations.updateItem.reset()
    mutations.removeItem.reset()
    mutations.clearBasket.reset()
  }

  if (basketQuery.isPending) {
    return (
      <LoadingState message="Loading your basket..." />
    )
  }

  if (basketQuery.isError) {
    return (
      <ErrorState
        error={basketQuery.error}
        onRetry={() => void basketQuery.refetch()}
      />
    )
  }

  if (items.length === 0) {
    return (
      <Stack spacing={3}>
        <Typography variant="h1">
          My basket
        </Typography>

        <EmptyState
          title="Your basket is empty"
          description="Explore our products and add something you like."
          actionLabel="Browse products"
          onAction={() => navigate('/products')}
        />
      </Stack>
    )
  }

  const isBusy =
    mutations.isPending ||
    basketQuery.isFetching

  return (
    <Stack spacing={3}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={2}
        sx={{
          justifyContent: 'space-between',
          alignItems: {
            sm: 'center',
          },
        }}
      >
        <Typography variant="h1">
          My basket
        </Typography>

        <Button
          color="error"
          disabled={isBusy}
          onClick={() => setClearDialogOpen(true)}
        >
          Clear basket
        </Button>
      </Stack>

      {isBusy && <LinearProgress />}

      {mutationError && (
        <ErrorState error={mutationError} />
      )}

      {products.isPending ? (
        <LoadingState
          message="Loading product information..."
        />
      ) : (
        <Box
          sx={{
            display: 'grid',
            gap: 3,
            alignItems: 'start',
            gridTemplateColumns: {
              xs: '1fr',
              lg: 'minmax(0, 2fr) minmax(300px, 1fr)',
            },
          }}
        >
          <Stack spacing={2}>
            {products.lines.map(({ item, product, available }) => (
              <BasketItemCard
                key={item.productId}
                item={item}
                product={product}
                available={available}
                disabled={isBusy}
                onUpdate={(quantity) => {
                  resetMutationErrors()

                  mutations.updateItem.mutate({
                    productId: item.productId,
                    quantity,
                  })
                }}
                onRemove={() => {
                  resetMutationErrors()

                  mutations.removeItem.mutate(
                    item.productId,
                  )
                }}
              />
            ))}
          </Stack>

          <BasketSummary
            totalQuantity={products.totalQuantity}
            estimatedTotal={products.estimatedTotal}
            canCheckout={
              !products.hasUnavailableProducts &&
              !isBusy
            }
          />
        </Box>
      )}

      <Dialog
        open={clearDialogOpen}
        onClose={() => {
          if (!mutations.clearBasket.isPending) {
            setClearDialogOpen(false)
          }
        }}
      >
        <DialogTitle>
          Clear your basket?
        </DialogTitle>

        <DialogContent>
          <DialogContentText>
            All products will be removed
            from your basket.
          </DialogContentText>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={mutations.clearBasket.isPending}
            onClick={() => setClearDialogOpen(false)}
          >
            Cancel
          </Button>

          <Button
            color="error"
            disabled={mutations.clearBasket.isPending}
            onClick={() => {
              resetMutationErrors()

              mutations.clearBasket.mutate(
                undefined,
                {
                  onSuccess: () =>
                    setClearDialogOpen(false),

                  onError: () =>
                    setClearDialogOpen(false),
                },
              )
            }}
          >
            Clear basket
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  )
}