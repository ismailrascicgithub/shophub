import { useState } from 'react';
import {
  Button,
  Chip,
  MenuItem,
  Pagination,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
} from '@mui/material';
import {
  keepPreviousData,
  useQuery,
} from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { adminApi } from '../api/adminApi';
import { AdminPageHeader } from '../components/AdminPageHeader';
import { AdminQueryState } from '../components/AdminQueryState';

const statuses = [
  'Pending',
  'StockReserved',
  'PaymentProcessing',
  'PaymentSucceeded',
  'Confirmed',
  'StockRejected',
  'PaymentFailed',
  'Compensating',
  'Cancelled',
];

function statusColor(status: string) {
  if (status === 'Confirmed') return 'success' as const;

  if (
    ['Cancelled', 'PaymentFailed', 'StockRejected'].includes(status)
  ) {
    return 'error' as const;
  }

  return 'warning' as const;
}

export function AdminOrdersPage() {
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');

  const orders = useQuery({
    queryKey: ['admin', 'orders', page, status],
    queryFn: () => adminApi.getOrders(page, status),
    placeholderData: keepPreviousData,
    refetchInterval: 10000,
  });

  const totalPages = Math.max(
    1,
    Math.ceil(
      (orders.data?.totalCount ?? 0) /
        (orders.data?.pageSize ?? 20),
    ),
  );

  return (
    <>
      <AdminPageHeader
        title="Orders"
        description="Review customer orders and checkout progress."
        action={
          <Button
            variant="outlined"
            disabled={orders.isFetching}
            onClick={() => void orders.refetch()}
          >
            Refresh
          </Button>
        }
      />

      <Stack spacing={2}>
        <TextField
          select
          label="Order status"
          size="small"
          value={status}
          sx={{ maxWidth: 300 }}
          onChange={(event) => {
            setStatus(event.target.value);
            setPage(1);
          }}
        >
          <MenuItem value="">All statuses</MenuItem>
          <MenuItem value="NeedsReview">Needs review</MenuItem>

          {statuses.map((value) => (
            <MenuItem key={value} value={value}>
              {value}
            </MenuItem>
          ))}
        </TextField>

        <AdminQueryState
          isPending={orders.isPending}
          error={orders.error}
          isEmpty={orders.data?.items.length === 0}
          emptyMessage="No orders match the selected filter."
          onRetry={() => void orders.refetch()}
        >
          <TableContainer component={Paper} variant="outlined">
            <Table sx={{ minWidth: 750 }}>
              <TableHead>
                <TableRow>
                  <TableCell>Order</TableCell>
                  <TableCell>Customer</TableCell>
                  <TableCell>Created</TableCell>
                  <TableCell>Status</TableCell>
                  <TableCell align="right">Total</TableCell>
                  <TableCell align="right">Actions</TableCell>
                </TableRow>
              </TableHead>

              <TableBody>
                {orders.data?.items.map((order) => (
                  <TableRow key={order.id}>
                    <TableCell>
                      {order.id.slice(0, 8)}
                    </TableCell>

                    <TableCell title={order.userId}>
                      {order.userId.slice(0, 12)}...
                    </TableCell>

                    <TableCell>
                      {new Date(order.createdAt).toLocaleString()}
                    </TableCell>

                    <TableCell>
                      <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap' }}>
                        <Chip label={order.status} color={statusColor(order.status)} size="small" />
                        {order.needsReview && <Chip label="Needs review" color="warning" size="small" />}
                      </Stack>
                    </TableCell>

                    <TableCell align="right">
                      {order.totalAmount.toFixed(2)}
                    </TableCell>

                    <TableCell align="right">
                      <Button
                        component={Link}
                        to={`/admin/orders/${order.id}`}
                      >
                        Details
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </AdminQueryState>

        <Pagination
          page={page}
          count={totalPages}
          disabled={orders.isFetching}
          onChange={(_, value) => setPage(value)}
        />
      </Stack>
    </>
  );
}
