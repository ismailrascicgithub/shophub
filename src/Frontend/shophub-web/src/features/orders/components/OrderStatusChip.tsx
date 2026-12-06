import { Chip } from '@mui/material'

import type { ChipProps } from '@mui/material'

import {
  getOrderStatusLabel,
} from '../types/orderStatus'

export function OrderStatusChip({
  status,
}: {
  status: string
}) {
  let color: ChipProps['color'] = 'default'

  switch (status) {
    case 'Confirmed':
      color = 'success'
      break

    case 'Cancelled':
    case 'StockRejected':
    case 'PaymentFailed':
      color = 'error'
      break

    case 'Compensating':
      color = 'warning'
      break

    case 'Pending':
    case 'StockReserved':
    case 'PaymentProcessing':
    case 'PaymentSucceeded':
      color = 'info'
      break
  }

  return (
    <Chip
      label={getOrderStatusLabel(status)}
      color={color}
      sx={{ alignSelf: 'flex-start' }}
    />
  )
}