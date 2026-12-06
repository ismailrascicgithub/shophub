import {
  Alert,
  FormControl,
  FormControlLabel,
  Paper,
  Radio,
  RadioGroup,
  Stack,
  Typography,
} from '@mui/material'

import {
  Controller,
  type Control,
} from 'react-hook-form'

import type {
  CheckoutFormValues,
} from '../checkoutSchema'

interface PaymentSimulationFormProps {
  control: Control<CheckoutFormValues>
  disabled: boolean
}

export function PaymentSimulationForm({
  control,
  disabled,
}: PaymentSimulationFormProps) {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Typography variant="h3">
          Payment
        </Typography>

        <Alert severity="info">
          ShopHub uses simulated payments.
          No real money will be charged.
        </Alert>

        <Controller
          name="paymentOutcome"
          control={control}
          render={({ field }) => (
            <FormControl disabled={disabled}>
              <RadioGroup
                {...field}
                aria-label="Simulated payment outcome"
              >
                <FormControlLabel
                  value="success"
                  control={<Radio />}
                  label="Simulate successful payment"
                />

                <FormControlLabel
                  value="failure"
                  control={<Radio />}
                  label="Simulate failed payment"
                />
              </RadioGroup>
            </FormControl>
          )}
        />
      </Stack>
    </Paper>
  )
}