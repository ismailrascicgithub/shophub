import { useState } from 'react'

import {
  Alert,
  Button,
  Stack,
  Typography,
} from '@mui/material'

import AddShoppingCartIcon
  from '@mui/icons-material/AddShoppingCart'

import {
  Link as RouterLink,
  useLocation,
} from 'react-router-dom'

import { useAuth } from '../../../auth/useAuth'
import { roles } from '../../../auth/auth.types'

import { useBasket } from '../hooks/useBasket'
import { useBasketMutations } from '../hooks/useBasketMutations'

import { QuantitySelector } from './QuantitySelector'

import { ErrorState }
  from '../../../components/common/ErrorState'

interface AddToBasketProps {
  productId: string
  isActive: boolean
  availableQuantity?: number
}

export function AddToBasket({
  productId,
  isActive,
  availableQuantity,
}: AddToBasketProps) {
  const auth = useAuth()
  const location = useLocation()

  const basketQuery = useBasket()
  const { addItem } = useBasketMutations()

  const [quantity, setQuantity] = useState(1)

  const existingQuantity =
    basketQuery.data?.items.find(
      (item) => item.productId === productId,
    )?.quantity ?? 0

  const maximumQuantity = Math.max(
    0,
    Math.min(
      100 - existingQuantity,
      (availableQuantity ?? 0) - existingQuantity,
    ),
  )

  const selectedQuantity = Math.min(
    quantity,
    Math.max(1, maximumQuantity),
  )

  if (!isActive) {
    return (
      <Alert severity="warning">
        This product is unavailable.
      </Alert>
    )
  }

  if (!auth.isInitialized) {
    return (
      <Typography color="text.secondary">
        Checking your session...
      </Typography>
    )
  }

  if (auth.error) {
    return (
      <Alert severity="warning">
        Sign-in is currently unavailable.
      </Alert>
    )
  }

  if (!auth.isAuthenticated) {
    return (
      <Button
        variant="contained"
        startIcon={<AddShoppingCartIcon />}
        onClick={() =>
          void auth.login(
            location.pathname +
            location.search +
            location.hash,
          )
        }
      >
        Sign in to purchase
      </Button>
    )
  }

  if (!auth.hasRole(roles.customer)) {
    return (
      <Alert severity="warning">
        A customer account is required.
      </Alert>
    )
  }

  if (basketQuery.isPending) {
    return (
      <Typography color="text.secondary">
        Loading basket...
      </Typography>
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

  return (
    <Stack spacing={2}>
      {existingQuantity > 0 && (
        <Typography
          variant="body2"
          color="text.secondary"
        >
          Already in basket: {existingQuantity}
        </Typography>
      )}

      {availableQuantity === undefined ? (
        <Alert severity="info">
          Product availability could not be verified.
        </Alert>
      ) : maximumQuantity === 0 ? (
        <Alert severity="warning">
          No additional quantity is available.
        </Alert>
      ) : (
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={2}
          sx={{
            alignItems: {
              sm: 'center',
            },
          }}
        >
          <QuantitySelector
            value={selectedQuantity}
            max={maximumQuantity}
            disabled={addItem.isPending}
            onChange={setQuantity}
          />

          <Button
            variant="contained"
            size="large"
            startIcon={<AddShoppingCartIcon />}
            disabled={
              addItem.isPending ||
              basketQuery.isFetching
            }
            onClick={() =>
              addItem.mutate({
                productId,
                quantity: selectedQuantity,
              })
            }
          >
            {addItem.isPending
              ? 'Adding...'
              : 'Add to basket'}
          </Button>
        </Stack>
      )}

      {addItem.isSuccess && (
        <Alert
          severity="success"
          action={
            <Button
              component={RouterLink}
              to="/basket"
              color="inherit"
              size="small"
            >
              View basket
            </Button>
          }
        >
          Product added to your basket.
        </Alert>
      )}

      {addItem.isError && (
        <ErrorState error={addItem.error} />
      )}

      <Typography
        variant="caption"
        color="text.secondary"
      >
        Stock is reserved only during checkout.
      </Typography>
    </Stack>
  )
}