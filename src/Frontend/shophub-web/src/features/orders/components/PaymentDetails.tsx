import {
  Alert,
  Chip,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  Payment,
} from '../../payment/api/payment.types'

import { formatCurrency }
  from '../../../utils/formatCurrency'

import { formatDate }
  from '../../../utils/formatDate'

export function PaymentDetails({
  payment,
}: {
  payment: Payment | null
}) {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={2}>
        <Typography variant="h3">
          Payment details
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Simulated payment
        </Typography>

        {!payment ? (
          <Alert severity="info">
            No payment record is available yet.
          </Alert>
        ) : (
          <>
            <Chip
              label={payment.status}
              color={
                payment.status === 'Succeeded'
                  ? 'success'
                  : payment.status === 'Failed'
                    ? 'error'
                    : 'default'
              }
              sx={{ alignSelf: 'flex-start' }}
            />

            <Typography>
              Amount: {formatCurrency(payment.amount, payment.currency)}
            </Typography>

            {payment.transactionReference && (
              <Typography
                variant="body2"
                sx={{ overflowWrap: 'anywhere' }}
              >
                Reference:{' '}
                {payment.transactionReference}
              </Typography>
            )}

            {payment.processedAt && (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                Processed:{' '}
                {formatDate(payment.processedAt)}
              </Typography>
            )}
          </>
        )}
      </Stack>
    </Paper>
  )
}
