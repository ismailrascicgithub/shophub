import { useRef, useState, type FormEvent } from 'react'

import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import {
  Link as RouterLink,
  useNavigate,
} from 'react-router-dom'

import {
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query'

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { ApiError } from '../../../api/ApiError'
import { catalogKeys } from '../../catalog/api/catalogKeys'
import { useAuth } from '../../../auth/useAuth'

import { useBasket }
  from '../../basket/hooks/useBasket'

import { useBasketProducts }
  from '../../basket/hooks/useBasketProducts'

import { ordersApi } from '../../orders/api/ordersApi'
import { orderKeys }
  from '../../orders/api/orderKeys'

import {
  checkoutSchema,
  type CheckoutFormValues,
} from '../checkoutSchema'

import { submitCheckout }
  from '../api/submitCheckout'

import { clearCheckoutAttempt, readCheckoutAttempt }
  from '../api/checkoutAttempt'

import { ShippingAddressForm }
  from '../components/ShippingAddressForm'

import { PaymentSimulationForm }
  from '../components/PaymentSimulationForm'

import { formatCurrency }
  from '../../../utils/formatCurrency'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { EmptyState }
  from '../../../components/common/EmptyState'

export function CheckoutPage() {
  const auth = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const submissionLock = useRef(false)
  const [startNewOpen, setStartNewOpen] = useState(false)

  const userId = auth.user?.id ?? ''

  const active = useQuery({
    queryKey: [...orderKeys.user(userId), 'active-checkouts'],
    queryFn: ({ signal }) => ordersApi.activeCheckouts(signal),
    enabled: auth.isAuthenticated && Boolean(userId),
    refetchInterval: 3000,
  })
  const basketQuery = useBasket(true)
  const version = basketQuery.data?.version
  const matchingOrder = active.data?.find(
    order => version && order.basketVersion === version,
  )
  const separateOrder = !matchingOrder && active.data?.some(order => order.awaitingPayment)

  const items = basketQuery.data?.items ?? []
  const overlapsPendingOrder = active.data?.some(order =>
    order.awaitingPayment && items.some(item => order.productIds.includes(item.productId)),
  )

  const products = useBasketProducts(items)

  const {
    control,
    handleSubmit,
    formState,
  } = useForm<CheckoutFormValues>({
    resolver: zodResolver(checkoutSchema),

    defaultValues: {
      fullName: [
        auth.user?.firstName,
        auth.user?.lastName,
      ].filter(Boolean).join(' '),

      addressLine: '',
      city: '',
      postalCode: '',
      country: '',
      phoneNumber: '',
      paymentOutcome: 'success',
    },
  })

  const mutation = useMutation({
    mutationFn: (values: CheckoutFormValues) =>
      submitCheckout(userId, values, products.lines.map(({ item, product }) => ({
        productId: item.productId,
        quantity: item.quantity,
        unitPrice: product?.price ?? 0,
      })).sort((a, b) => a.productId.localeCompare(b.productId))),

    onError: async (error) => {
      if (error instanceof ApiError && error.status === 422) {
        await queryClient.invalidateQueries({ queryKey: ['inventory', 'availability'] })
      }
      if (error instanceof ApiError && error.problem.type === 'urn:shophub:checkout:items-changed') {
        await Promise.all([
          basketQuery.refetch(),
          queryClient.invalidateQueries({ queryKey: catalogKeys.products() }),
        ])
      }
    },

    retry: false,

    onSuccess: (response) => {
      void queryClient.invalidateQueries({
        queryKey: orderKeys.user(userId),
      })

      navigate(
        `/orders/${response.orderId}`,
        {
          replace: true,
        },
      )
    },
  })

  const onSubmit = async (
    event: FormEvent<HTMLFormElement>,
  ) => {
    if (matchingOrder) {
      event.preventDefault()
      navigate(`/orders/${matchingOrder.orderId}`)
      return
    }
    await handleSubmit(async (values) => {
      if (submissionLock.current || !canSubmit) {
        return
      }

      submissionLock.current = true

      try {
        await mutation.mutateAsync(values)
      } catch {
        // The mutation error is displayed below.
      } finally {
        submissionLock.current = false
      }
    })(event)
  }

  if (!auth.isAuthenticated) {
    return (
      <Alert severity="warning">
        Please sign in before proceeding to checkout.
      </Alert>
    )
  }

  if (!userId) {
    return (
      <Alert severity="error">
        Your user identifier is unavailable.
        Please sign out and sign in again.
      </Alert>
    )
  }

  if (active.isError) {
    return <ErrorState error={active.error} onRetry={() => void active.refetch()} />
  }

  if (basketQuery.isPending || active.isPending) {
    return (
      <LoadingState message="Preparing checkout..." />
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

  const existingAttempt = readCheckoutAttempt(userId)

  if (items.length === 0 && !existingAttempt) {
    return (
      <EmptyState
        title="Your basket is empty"
        description="Add products before proceeding to checkout."
        actionLabel="Browse products"
        onAction={() => navigate('/products')}
      />
    )
  }

  const isBusy =
    mutation.isPending ||
    formState.isSubmitting

  const canSubmit =
    Boolean(userId) &&
    !isBusy &&
    (
      Boolean(existingAttempt) ||
      (
        items.length > 0 &&
        !products.isPending &&
        !products.hasUnavailableProducts &&
        !basketQuery.isFetching
      )
    )

  return (
    <Stack spacing={3}>
      <Typography variant="h1">
        Checkout
      </Typography>

      {matchingOrder && (
        <Alert severity="info">
          This basket already has an order in progress. Continue to see its status.
        </Alert>
      )}

      {!existingAttempt && separateOrder && overlapsPendingOrder && (
        <Alert severity="info">
          Some items in your basket are already in an order awaiting payment.
          Placing a new order will order those items again.
        </Alert>
      )}

      {!matchingOrder && existingAttempt && !isBusy && !mutation.isSuccess && (
        <Alert
          severity="warning"
          action={
            <Stack direction="row" sx={{ flexWrap: 'wrap' }}>
              <Button
                component={RouterLink}
                to="/orders"
                color="inherit"
                size="small"
              >
                View orders
              </Button>
              <Button
                color="inherit"
                size="small"
                onClick={() => setStartNewOpen(true)}
              >
                Start new checkout
              </Button>
            </Stack>
          }
        >
          A previous checkout attempt exists.
          Retry using the original checkout information.
          Check your orders if the result is uncertain.
        </Alert>
      )}

      <Dialog open={startNewOpen} onClose={() => setStartNewOpen(false)}>
        <DialogTitle>Start a new checkout?</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Check My orders first if the previous result is uncertain.
            Any order already placed will remain in your order history.
            Your next checkout will use the current basket.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setStartNewOpen(false)}>Keep previous attempt</Button>
          <Button onClick={() => {
            clearCheckoutAttempt(userId)
            mutation.reset()
            setStartNewOpen(false)
            void basketQuery.refetch()
          }}>
            Start new checkout
          </Button>
        </DialogActions>
      </Dialog>

      {mutation.isError && (
        <ErrorState error={mutation.error} />
      )}

      {!matchingOrder && !existingAttempt &&
        products.hasUnavailableProducts &&
        !products.isPending && (
          <Alert severity="warning">
            Some products are unavailable.
            Return to your basket before placing an order.
          </Alert>
        )}

      <Box
        component="form"
        onSubmit={onSubmit}
        noValidate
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
        <Stack spacing={3}>
          <ShippingAddressForm
            control={control}
            disabled={isBusy || Boolean(matchingOrder)}
          />

          <PaymentSimulationForm
            control={control}
            disabled={isBusy || Boolean(matchingOrder)}
          />
        </Stack>

        <Paper variant="outlined" sx={{ p: 3 }}>
          <Stack spacing={3}>
            <Typography variant="h3">
              Order summary
            </Typography>

            {products.isPending ? (
              <Typography color="text.secondary">
                Loading product information...
              </Typography>
            ) : (
              products.lines.map(({ item, product }) => (
                <Stack
                  key={item.productId}
                  direction="row"
                  spacing={2}
                  sx={{
                    justifyContent: 'space-between',
                  }}
                >
                  <Typography variant="body2">
                    {product?.name ?? 'Unavailable product'}
                    {' × '}
                    {item.quantity}
                  </Typography>

                  <Typography variant="body2">
                    {product
                      ? formatCurrency(
                          Math.round(product.price * 100) *
                            item.quantity / 100,
                        )
                      : '—'}
                  </Typography>
                </Stack>
              ))
            )}

            <Divider />

            <Typography sx={{ fontWeight: 600 }}>
              Current basket estimate
            </Typography>

            <Typography
              variant="h4"
              color="primary"
              sx={{ fontWeight: 700 }}
            >
              {formatCurrency(products.estimatedTotal)}
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              The final order amount is calculated
              by the server.
            </Typography>

            <Button
              type="submit"
              variant="contained"
              size="large"
              disabled={matchingOrder ? isBusy : !canSubmit}
              fullWidth
            >
              {isBusy ? 'Placing order...'
                : matchingOrder ? 'Continue existing order'
                : existingAttempt ? 'Retry checkout'
                : separateOrder ? 'Place new order'
                : 'Place order'}
            </Button>

            <Button
              component={RouterLink}
              to="/basket"
              disabled={isBusy}
            >
              Back to basket
            </Button>
          </Stack>
        </Paper>
      </Box>
    </Stack>
  )
}
