import { useState } from 'react'

import {
  Alert,
  Button,
  LinearProgress,
  MenuItem,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import { useNavigate } from 'react-router-dom'

import { useAuth }
  from '../../../auth/useAuth'

import { useOrders }
  from '../hooks/useOrders'

import { OrderHistoryCard }
  from '../components/OrderHistoryCard'

import {
  isTerminalOrderStatus,
} from '../types/orderStatus'

import {
  readCheckoutAttempt,
  clearCheckoutAttempt,
} from '../../checkout/api/checkoutAttempt'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { EmptyState }
  from '../../../components/common/EmptyState'

type OrderFilter =
  | 'all'
  | 'processing'
  | 'confirmed'
  | 'cancelled'

export function OrdersPage() {
  const auth = useAuth()
  const navigate = useNavigate()

  const ordersQuery = useOrders()

  const userId = auth.user?.id ?? ''

  const [filter, setFilter] =
    useState<OrderFilter>('all')

  const [attemptCleared, setAttemptCleared] =
    useState(false)

  if (ordersQuery.isPending) {
    return (
      <LoadingState message="Loading your orders..." />
    )
  }

  if (ordersQuery.isError) {
    return (
      <ErrorState
        error={ordersQuery.error}
        onRetry={() => void ordersQuery.refetch()}
      />
    )
  }

  const orders = [...ordersQuery.data].sort(
    (first, second) =>
      Date.parse(second.createdAt) -
      Date.parse(first.createdAt),
  )

  const attempt =
    attemptCleared
      ? null
      : readCheckoutAttempt(userId)

  const matchingOrder = orders.find(
    (order) => order.id === attempt?.orderId,
  )

  const filteredOrders = orders.filter((order) => {
    switch (filter) {
      case 'processing':
        return !isTerminalOrderStatus(order.status)

      case 'confirmed':
        return order.status === 'Confirmed'

      case 'cancelled':
        return order.status === 'Cancelled'

      default:
        return true
    }
  })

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
          My orders
        </Typography>

        <Button
          variant="outlined"
          disabled={ordersQuery.isFetching}
          onClick={() => void ordersQuery.refetch()}
        >
          Refresh
        </Button>
      </Stack>

      {ordersQuery.isFetching && (
        <LinearProgress />
      )}

      {attempt && (
        <Alert severity="warning">
          <Stack spacing={1}>
            <Typography variant="body2">
              A previous checkout attempt is saved.
              Review its result before creating another order.
            </Typography>

            {matchingOrder ? (
              <Button
                color="inherit"
                onClick={() =>
                  navigate(`/orders/${matchingOrder.id}`)
                }
                sx={{ alignSelf: 'flex-start' }}
              >
                View existing order
              </Button>
            ) : (
              <Typography variant="caption">
                The saved attempt has no verified order
                identifier. Retry the original checkout
                instead of submitting a new one.
              </Typography>
            )}

            {matchingOrder &&
              isTerminalOrderStatus(
                matchingOrder.status,
              ) && (
                <Button
                  color="inherit"
                  onClick={() => {
                    clearCheckoutAttempt(userId)
                    setAttemptCleared(true)
                  }}
                  sx={{ alignSelf: 'flex-start' }}
                >
                  Finish previous checkout
                </Button>
              )}
          </Stack>
        </Alert>
      )}

      <TextField
        select
        label="Order status"
        value={filter}
        onChange={(event) =>
          setFilter(
            event.target.value as OrderFilter,
          )
        }
        sx={{ maxWidth: 300 }}
      >
        <MenuItem value="all">
          All orders
        </MenuItem>

        <MenuItem value="processing">
          Processing
        </MenuItem>

        <MenuItem value="confirmed">
          Confirmed
        </MenuItem>

        <MenuItem value="cancelled">
          Cancelled
        </MenuItem>
      </TextField>

      {orders.length === 0 ? (
        <EmptyState
          title="No orders yet"
          description="Your completed and pending orders will appear here."
          actionLabel="Browse products"
          onAction={() => navigate('/products')}
        />
      ) : filteredOrders.length === 0 ? (
        <EmptyState
          title="No matching orders"
          description="Try selecting a different order status."
          actionLabel="Show all orders"
          onAction={() => setFilter('all')}
        />
      ) : (
        <>
          <Typography color="text.secondary">
            {filteredOrders.length} orders
          </Typography>

          {filteredOrders.map((order) => (
            <OrderHistoryCard
              key={order.id}
              order={order}
            />
          ))}
        </>
      )}
    </Stack>
  )
}