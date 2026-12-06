import {
  Alert,
  Button,
  Divider,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import { Link as RouterLink } from 'react-router-dom'

import { formatCurrency }
  from '../../../utils/formatCurrency'

interface BasketSummaryProps {
  totalQuantity: number
  estimatedTotal: number
  canCheckout: boolean
}

export function BasketSummary({
  totalQuantity,
  estimatedTotal,
  canCheckout,
}: BasketSummaryProps) {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Typography variant="h3">
          Order summary
        </Typography>

        <Stack
          direction="row"
          sx={{
            justifyContent: 'space-between',
          }}
        >
          <Typography color="text.secondary">
            Items
          </Typography>

          <Typography>
            {totalQuantity}
          </Typography>
        </Stack>

        <Divider />

        <Stack
          direction="row"
          sx={{
            justifyContent: 'space-between',
            alignItems: 'center',
          }}
        >
          <Typography sx={{ fontWeight: 600 }}>
            Estimated total
          </Typography>

          <Typography
            variant="h5"
            color="primary"
            sx={{ fontWeight: 700 }}
          >
            {formatCurrency(estimatedTotal)}
          </Typography>
        </Stack>

        <Typography
          variant="caption"
          color="text.secondary"
        >
          Final prices and stock availability
          are validated during checkout.
        </Typography>

        {!canCheckout && (
          <Alert severity="info">
            Checkout is currently unavailable.
          </Alert>
        )}

        <Button
          component={RouterLink}
          to="/checkout"
          variant="contained"
          size="large"
          disabled={!canCheckout}
          fullWidth
        >
          Proceed to checkout
        </Button>

        <Button
          component={RouterLink}
          to="/products"
          fullWidth
        >
          Continue shopping
        </Button>
      </Stack>
    </Paper>
  )
}