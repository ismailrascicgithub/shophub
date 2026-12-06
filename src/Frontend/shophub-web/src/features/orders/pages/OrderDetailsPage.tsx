import {
  useEffect,
  useRef,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import {
  Link as RouterLink,
  useParams,
} from 'react-router-dom'

import { useQueryClient }
  from '@tanstack/react-query'

import { z } from 'zod'

import { useAuth }
  from '../../../auth/useAuth'

import { ApiError }
  from '../../../api/ApiError'

import { useOrder }
  from '../hooks/useOrder'

import { usePayment }
  from '../../payment/api/usePayment'

import { orderKeys }
  from '../api/orderKeys'

import { basketKeys }
  from '../../basket/api/basketKeys'

import {
  isTerminalOrderStatus,
} from '../types/orderStatus'

import {
  clearCheckoutAttempt,
  readCheckoutAttempt,
} from '../../checkout/api/checkoutAttempt'

import { OrderStatusChip }
  from '../components/OrderStatusChip'

import { OrderProgress }
  from '../components/OrderProgress'

import { OrderItems }
  from '../components/OrderItems'

import { PaymentDetails }
  from '../components/PaymentDetails'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { NotFoundPage }
  from '../../../pages/NotFoundPage'

import { formatDate }
  from '../../../utils/formatDate'

const POLLING_TIMEOUT_MS = 120_000

function OrderDetailsContent({
  orderId,
}: {
  orderId: string
}) {
  const auth = useAuth()
  const queryClient = useQueryClient()

  const userId = auth.user?.id ?? ''

  const [pollingEnabled, setPollingEnabled] =
    useState(true)

  const finalizedOrder = useRef<string | null>(null)

  const orderQuery = useOrder(
    orderId,
    pollingEnabled,
  )

  const order = orderQuery.data

  const terminal = Boolean(
    order &&
    isTerminalOrderStatus(order.status),
  )

  const paymentQuery = usePayment(
    orderId,
    Boolean(order),
    pollingEnabled && !terminal,
  )

  useEffect(() => {
    if (!pollingEnabled || terminal) {
      return
    }

    const timer = window.setTimeout(() => {
      setPollingEnabled(false)
    }, POLLING_TIMEOUT_MS)

    return () => window.clearTimeout(timer)
  }, [pollingEnabled, terminal])

  useEffect(() => {
    if (
      !order ||
      !terminal ||
      finalizedOrder.current === order.id
    ) {
      return
    }

    finalizedOrder.current = order.id

    const attempt = readCheckoutAttempt(userId)

    if (attempt?.orderId === order.id) {
      clearCheckoutAttempt(userId)
    }

    void queryClient.invalidateQueries({
      queryKey: basketKeys.current(userId),
    })

    void queryClient.invalidateQueries({
      queryKey: orderKeys.list(userId),
    })

    void queryClient.invalidateQueries({
      queryKey: ['inventory', 'availability'],
    })

    void queryClient.invalidateQueries({
      queryKey: ['payments', userId, order.id],
    })

    // Basket cleanup is an asynchronous consumer.
    // Refetch again to account for eventual consistency.
    const timer = window.setTimeout(() => {
      void queryClient.invalidateQueries({
        queryKey: basketKeys.current(userId),
      })
    }, 3_000)

    return () => window.clearTimeout(timer)
  }, [
    order,
    terminal,
    userId,
    queryClient,
  ])

  if (orderQuery.isPending) {
    return (
      <LoadingState message="Loading your order..." />
    )
  }

  if (orderQuery.isError && !order) {
    if (
      orderQuery.error instanceof ApiError &&
      orderQuery.error.status === 404
    ) {
      return <NotFoundPage />
    }

    return (
      <ErrorState
        error={orderQuery.error}
        onRetry={() => void orderQuery.refetch()}
      />
    )
  }

  if (!order) {
    return <NotFoundPage />
  }

  const address = order.shippingAddress

  return (
    <Stack spacing={3}>
      <Button
        component={RouterLink}
        to="/orders"
        sx={{ alignSelf: 'flex-start' }}
      >
        Back to orders
      </Button>

      <Stack spacing={1}>
        <Typography variant="h1">
          Order details
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{ overflowWrap: 'anywhere' }}
        >
          Order ID: {order.id}
        </Typography>

        <Typography color="text.secondary">
          Created: {formatDate(order.createdAt)}
        </Typography>

        <OrderStatusChip status={order.status} />
      </Stack>

      {orderQuery.isError && (
        <ErrorState
          error={orderQuery.error}
          onRetry={() => void orderQuery.refetch()}
        />
      )}

      {!pollingEnabled && !terminal && (
        <Alert
          severity="info"
          action={
            <Button
              color="inherit"
              onClick={() => {
                setPollingEnabled(true)
                void orderQuery.refetch()
                void paymentQuery.refetch()
              }}
            >
              Resume
            </Button>
          }
        >
          Your order is taking longer than expected.
          Automatic status checks have been paused.
        </Alert>
      )}

      <OrderProgress status={order.status} />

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
        <OrderItems
          items={order.items}
          totalAmount={order.totalAmount}
          currency={order.currency}
        />

        <Stack spacing={3}>
          <Paper variant="outlined" sx={{ p: 3 }}>
            <Stack spacing={2}>
              <Typography variant="h3">
                Shipping address
              </Typography>

              {address ? (
                <Stack
                  spacing={0.5}
                  sx={{ overflowWrap: 'anywhere' }}
                >
                  <Typography sx={{ fontWeight: 600 }}>
                    {address.fullName}
                  </Typography>

                  <Typography>
                    {address.street}
                  </Typography>

                  <Typography>
                    {address.postalCode}{' '}
                    {address.city}
                  </Typography>

                  <Typography>
                    {address.country}
                  </Typography>

                  {address.phoneNumber && (
                    <Typography color="text.secondary">
                      Phone: {address.phoneNumber}
                    </Typography>
                  )}
                </Stack>
              ) : (
                <Typography color="text.secondary">
                  Shipping address is unavailable.
                </Typography>
              )}
            </Stack>
          </Paper>

          {paymentQuery.isPending ? (
            <LoadingState
              message="Loading payment information..."
            />
          ) : paymentQuery.isError ? (
            <ErrorState
              error={paymentQuery.error}
              onRetry={() => void paymentQuery.refetch()}
            />
          ) : (
            <PaymentDetails
              payment={paymentQuery.data ?? null}
            />
          )}
        </Stack>
      </Box>

      <Typography
        variant="caption"
        color="text.secondary"
      >
        Last updated: {formatDate(order.updatedAt)}
      </Typography>

      <Button
        variant="outlined"
        disabled={orderQuery.isFetching}
        onClick={() => {
          void orderQuery.refetch()
          void paymentQuery.refetch()
        }}
        sx={{ alignSelf: 'flex-start' }}
      >
        Refresh order
      </Button>
    </Stack>
  )
}

export function OrderDetailsPage() {
  const { id } = useParams()

  const result = z.guid().safeParse(id)

  if (!result.success) {
    return <NotFoundPage />
  }

  return (
    <OrderDetailsContent
      key={result.data}
      orderId={result.data}
    />
  )
}