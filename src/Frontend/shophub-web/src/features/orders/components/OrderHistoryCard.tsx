import {
  Button,
  Card,
  Stack,
  Typography,
} from '@mui/material'

import {
  Link as RouterLink,
} from 'react-router-dom'

import type {
  OrderSummary,
} from '../types/order.types'

import { OrderStatusChip }
  from './OrderStatusChip'

import { formatCurrency }
  from '../../../utils/formatCurrency'

import { formatDate }
  from '../../../utils/formatDate'

export function OrderHistoryCard({
  order,
}: {
  order: OrderSummary
}) {
  return (
    <Card sx={{ p: 3 }}>
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        spacing={3}
        sx={{
          alignItems: {
            md: 'center',
          },
          justifyContent: 'space-between',
        }}
      >
        <Stack spacing={1}>
          <Typography sx={{ fontWeight: 700 }}>
            Order #{order.id.slice(0, 8)}
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            {formatDate(order.createdAt)}
          </Typography>

          <OrderStatusChip status={order.status} />
        </Stack>

        <Stack
          spacing={1}
          sx={{
            alignItems: {
              md: 'flex-end',
            },
          }}
        >
          <Typography
            variant="caption"
            color="text.secondary"
          >
            Order total
          </Typography>

          <Typography
            variant="h5"
            sx={{ fontWeight: 700 }}
          >
            {formatCurrency(
              order.totalAmount,
              order.currency,
            )}
          </Typography>
        </Stack>

        <Button
          component={RouterLink}
          to={`/orders/${order.id}`}
          variant="outlined"
        >
          View details
        </Button>
      </Stack>
    </Card>
  )
}