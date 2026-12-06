import {
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  OrderItem,
} from '../types/order.types'

import { formatCurrency }
  from '../../../utils/formatCurrency'

interface OrderItemsProps {
  items: OrderItem[]
  totalAmount: number
}

export function OrderItems({
  items,
  totalAmount,
}: OrderItemsProps) {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Typography variant="h3">
          Order items
        </Typography>

        {items.map((item) => (
          <Stack
            key={item.id}
            direction="row"
            spacing={2}
            sx={{
              justifyContent: 'space-between',
            }}
          >
            <Stack spacing={0.5}>
              <Typography sx={{ fontWeight: 600 }}>
                {item.productName}
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
              >
                {item.quantity} ×{' '}
                {formatCurrency(item.unitPrice)}
              </Typography>
            </Stack>

            <Typography sx={{ fontWeight: 600 }}>
              {formatCurrency(
                (Math.round(item.unitPrice * 100) *
                  item.quantity) / 100,
              )}
            </Typography>
          </Stack>
        ))}

        <Divider />

        <Stack
          direction="row"
          sx={{
            justifyContent: 'space-between',
            alignItems: 'center',
          }}
        >
          <Typography sx={{ fontWeight: 600 }}>
            Order total
          </Typography>

          <Typography
            variant="h5"
            color="primary"
            sx={{ fontWeight: 700 }}
          >
            {formatCurrency(totalAmount)}
          </Typography>
        </Stack>
      </Stack>
    </Paper>
  )
}