import {
  Alert,
  Button,
  LinearProgress,
  Paper,
  Stack,
  Step,
  StepLabel,
  Stepper,
  Typography,
} from '@mui/material'

import {
  Link as RouterLink,
} from 'react-router-dom'

import {
  getOrderStatusLabel,
} from '../types/orderStatus'

const steps = [
  'Order received',
  'Stock reserved',
  'Payment processed',
  'Order confirmed',
]

function getActiveStep(status: string): number {
  switch (status) {
    case 'StockReserved':
    case 'PaymentProcessing':
      return 2

    case 'PaymentSucceeded':
      return 3

    case 'Confirmed':
      return 4

    default:
      return 1
  }
}

export function OrderProgress({
  status,
}: {
  status: string
}) {
  if (status === 'Confirmed') {
    return (
      <Alert
        severity="success"
        action={
          <Button
            component={RouterLink}
            to="/products"
            color="inherit"
          >
            Continue shopping
          </Button>
        }
      >
        Your order has been confirmed successfully.
      </Alert>
    )
  }

  if (status === 'Cancelled') {
    return (
      <Alert
        severity="error"
        action={
          <Button
            component={RouterLink}
            to="/basket"
            color="inherit"
          >
            View basket
          </Button>
        }
      >
        Your order was cancelled.
        Review your basket before trying again.
      </Alert>
    )
  }

  if (
    status === 'PaymentFailed' ||
    status === 'StockRejected' ||
    status === 'Compensating'
  ) {
    return (
      <Paper variant="outlined" sx={{ p: 3 }}>
        <Stack spacing={2}>
          <Alert severity="warning">
            {getOrderStatusLabel(status)}.
            The order is not finalized yet.
          </Alert>

          <LinearProgress />

          <Typography color="text.secondary">
            Waiting for the checkout process to finish.
          </Typography>
        </Stack>
      </Paper>
    )
  }

  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Typography variant="h3">
          Processing your order
        </Typography>

        <LinearProgress />

        <Stepper
          activeStep={getActiveStep(status)}
          orientation="vertical"
        >
          {steps.map((step) => (
            <Step key={step}>
              <StepLabel>{step}</StepLabel>
            </Step>
          ))}
        </Stepper>

        <Typography color="text.secondary">
          You may leave this page and check
          your order again later.
        </Typography>
      </Stack>
    </Paper>
  )
}