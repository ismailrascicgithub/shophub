import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';
import { useMutation, useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { z } from 'zod';
import { adminApi } from '../api/adminApi';
import type { CheckoutRecoveryPhase } from '../types/admin.types';
import { AdminPageHeader } from '../components/AdminPageHeader';
import { AdminQueryState } from '../components/AdminQueryState';

const terminalStatuses = ['Confirmed', 'Cancelled'];
const recoveryLabels = {
  AwaitingStock: { phase: 'Stock reservation', action: 'Retry stock reservation' },
  AwaitingPayment: { phase: 'Payment result', action: 'Retry payment' },
  AwaitingStockCommit: { phase: 'Stock confirmation', action: 'Retry stock confirmation' },
  AwaitingStockRelease: { phase: 'Stock release', action: 'Retry stock release' },
};

function formatAmount(amount: number, currency: string) {
  return new Intl.NumberFormat('en-IE', {
    style: 'currency',
    currency,
  }).format(amount);
}

export function AdminOrderDetailsPage() {
  const { id } = useParams<{ id: string }>();

  const parsedId = z.guid().safeParse(id);
  const orderId = parsedId.success
    ? parsedId.data
    : undefined;

  const order = useQuery({
    queryKey: ['admin', 'order', orderId],
    queryFn: () => adminApi.getOrder(orderId!),
    enabled: Boolean(orderId),

    refetchInterval: (query) => {
      if (query.state.status === 'error') {
        return false;
      }

      const status = query.state.data?.status;

      return status && terminalStatuses.includes(status)
        ? false
        : 3000;
    },

    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
  });

  const cancellation = useMutation({
    mutationFn: (phase: CheckoutRecoveryPhase) => adminApi.cancelOrder(orderId!, phase),
    onSettled: () => order.refetch(),
  });

  const retryCheckout = useMutation({
    mutationFn: (phase: CheckoutRecoveryPhase) => adminApi.retryCheckout(orderId!, phase),
    onSettled: () => order.refetch(),
  });

  if (!orderId) {
    return (
      <Stack spacing={2}>
        <Alert severity="error">
          Invalid order identifier.
        </Alert>

        <Button component={Link} to="/admin/orders">
          Back to orders
        </Button>
      </Stack>
    );
  }

  const data = order.data;
  const recovery = data?.checkoutRecovery;

  return (
    <>
      <AdminPageHeader
        title="Order details"
        description={`Order ${orderId}`}
        action={
          <Button component={Link} to="/admin/orders">
            Back to orders
          </Button>
        }
      />

      <AdminQueryState
        isPending={order.isPending}
        error={order.error}
        onRetry={() => void order.refetch()}
      >
        {data && (
          <Stack spacing={3}>
            {recovery && (
              <Alert
                severity={recovery.needsReview ? 'warning' : 'info'}
                action={recovery.needsReview && (
                  <Stack direction="row">
                    {(recovery.phase === 'AwaitingStock' ||
                      (recovery.phase === 'AwaitingPayment' && !recovery.paymentCancellationRequested)) && (
                      <Button
                        color="error"
                        disabled={cancellation.isPending || retryCheckout.isPending}
                        onClick={() => {
                          if (window.confirm('Request cancellation? A completed payment will still be honoured.')) {
                            cancellation.mutate(recovery.phase);
                          }
                        }}
                      >
                        Cancel order
                      </Button>
                    )}
                    <Button
                      color="inherit"
                      disabled={retryCheckout.isPending || cancellation.isPending}
                      onClick={() => retryCheckout.mutate(recovery.phase)}
                    >
                      {recovery.paymentCancellationRequested
                        ? 'Retry cancellation'
                        : recoveryLabels[recovery.phase].action}
                    </Button>
                  </Stack>
                )}
              >
                <Typography sx={{ fontWeight: 600 }}>
                  {recovery.needsReview ? 'Needs review' : 'Checkout recovery'}
                </Typography>
                <Typography>
                  Phase: {recoveryLabels[recovery.phase].phase}
                </Typography>
                <Typography>
                  Automatic retries: {recovery.automaticAttempts} / {recovery.maxAutomaticAttempts}
                </Typography>
                {recovery.needsReview && recovery.phase === 'AwaitingPayment' && !recovery.paymentCancellationRequested && (
                  <Typography>
                    Automatic charges are paused. Retry payment authorizes this order only.
                    A payment already made can still be confirmed.
                  </Typography>
                )}
                {recovery.lastAttemptAt && (
                  <Typography>
                    Last retry: {new Date(recovery.lastAttemptAt).toLocaleString()}
                  </Typography>
                )}
              </Alert>
            )}
            {recovery?.needsReview && recovery.phase === 'AwaitingStockCommit' && (
              <Alert severity="info">Payment succeeded. Cancellation requires a refund.</Alert>
            )}
            {cancellation.isError && <Alert severity="error">{cancellation.error.message}</Alert>}
            {recovery?.paymentCancellationRequested && (
              <Alert severity="info">Cancellation requested. Waiting for confirmation.</Alert>
            )}
            {retryCheckout.isError && (
              <Alert severity="error">{retryCheckout.error.message}</Alert>
            )}
            {retryCheckout.isSuccess && recovery && retryCheckout.variables === recovery.phase &&
              !terminalStatuses.includes(data.status) && (
              <Alert severity="success">Checkout retry queued.</Alert>
            )}
            <Card variant="outlined">
              <CardContent>
                <Stack spacing={2}>
                  <Stack
                    direction={{ xs: 'column', sm: 'row' }}
                    spacing={2}
                    sx={{
                      justifyContent: 'space-between',
                      alignItems: {
                        xs: 'flex-start',
                        sm: 'center',
                      },
                    }}
                  >
                    <Typography variant="h6">
                      Order information
                    </Typography>

                    <Chip
                      label={data.status}
                      color={
                        data.status === 'Confirmed'
                          ? 'success'
                          : data.status === 'Cancelled'
                            ? 'error'
                            : 'warning'
                      }
                    />
                  </Stack>

                  <Divider />

                  <Typography
                    sx={{ overflowWrap: 'anywhere' }}
                  >
                    <strong>Order ID:</strong> {data.id}
                  </Typography>

                  <Typography
                    sx={{ overflowWrap: 'anywhere' }}
                  >
                    <strong>Customer:</strong> {data.userId}
                  </Typography>

                  <Typography>
                    <strong>Created:</strong>{' '}
                    {new Date(
                      data.createdAt,
                    ).toLocaleString()}
                  </Typography>

                  <Typography>
                    <strong>Updated:</strong>{' '}
                    {new Date(
                      data.updatedAt,
                    ).toLocaleString()}
                  </Typography>

                  <Typography>
                    <strong>Currency:</strong> {data.currency}
                  </Typography>

                  <Divider />

                  <Typography
                    variant="h6"
                    sx={{ fontWeight: 600 }}
                  >
                    Total:{' '}
                    {formatAmount(
                      data.totalAmount,
                      data.currency,
                    )}
                  </Typography>
                </Stack>
              </CardContent>
            </Card>

            <Card variant="outlined">
              <CardContent>
                <Stack spacing={1}>
                  <Typography
                    variant="h6"
                    sx={{ fontWeight: 600 }}
                  >
                    Shipping address
                  </Typography>

                  <Divider />

                  {data.shippingAddress ? (
                    <>
                      <Typography>
                        <strong>Full name:</strong>{' '}
                        {data.shippingAddress.fullName}
                      </Typography>

                      <Typography>
                        <strong>Street:</strong>{' '}
                        {data.shippingAddress.street}
                      </Typography>

                      <Typography>
                        <strong>City:</strong>{' '}
                        {data.shippingAddress.city}
                      </Typography>

                      <Typography>
                        <strong>Postal code:</strong>{' '}
                        {data.shippingAddress.postalCode}
                      </Typography>

                      <Typography>
                        <strong>Country:</strong>{' '}
                        {data.shippingAddress.country}
                      </Typography>

                      <Typography>
                        <strong>Phone number:</strong>{' '}
                        {data.shippingAddress.phoneNumber}
                      </Typography>
                    </>
                  ) : (
                    <Typography color="text.secondary">
                      Shipping address is unavailable.
                    </Typography>
                  )}
                </Stack>
              </CardContent>
            </Card>

            {data.failureReason && (
              <Alert severity="error">
                <strong>Failure reason:</strong>{' '}
                {data.failureReason}
              </Alert>
            )}

            <Typography
              variant="h6"
              sx={{ fontWeight: 600 }}
            >
              Order items
            </Typography>

            <TableContainer
              component={Paper}
              variant="outlined"
            >
              <Table
                sx={{ minWidth: 500 }}
                aria-label="Order items"
              >
                <TableHead>
                  <TableRow>
                    <TableCell>Product</TableCell>

                    <TableCell align="right">
                      Unit price
                    </TableCell>

                    <TableCell align="right">
                      Quantity
                    </TableCell>

                    <TableCell align="right">
                      Subtotal
                    </TableCell>
                  </TableRow>
                </TableHead>

                <TableBody>
                  {data.items.map((item) => (
                    <TableRow key={item.productId}>
                      <TableCell>
                        {item.productName}
                      </TableCell>

                      <TableCell align="right">
                        {formatAmount(
                          item.unitPrice,
                          data.currency,
                        )}
                      </TableCell>

                      <TableCell align="right">
                        {item.quantity}
                      </TableCell>

                      <TableCell align="right">
                        {formatAmount(
                          item.totalPrice,
                          data.currency,
                        )}
                      </TableCell>
                    </TableRow>
                  ))}

                  {data.items.length === 0 && (
                    <TableRow>
                      <TableCell
                        colSpan={4}
                        align="center"
                      >
                        No order items found.
                      </TableCell>
                    </TableRow>
                  )}

                  <TableRow>
                    <TableCell
                      colSpan={3}
                      align="right"
                      sx={{ fontWeight: 700 }}
                    >
                      Total
                    </TableCell>

                    <TableCell
                      align="right"
                      sx={{ fontWeight: 700 }}
                    >
                      {formatAmount(
                        data.totalAmount,
                        data.currency,
                      )}
                    </TableCell>
                  </TableRow>
                </TableBody>
              </Table>
            </TableContainer>

            {!terminalStatuses.includes(data.status) && (
              <Alert severity="info">
                Checkout is still being processed.
                Order status is refreshed automatically.
              </Alert>
            )}

            <Stack
              direction="row"
              sx={{ justifyContent: 'flex-end' }}
            >
              <Button
                variant="outlined"
                disabled={order.isFetching}
                onClick={() => void order.refetch()}
              >
                {order.isFetching
                  ? 'Refreshing...'
                  : 'Refresh order'}
              </Button>
            </Stack>
          </Stack>
        )}
      </AdminQueryState>
    </>
  );
}
