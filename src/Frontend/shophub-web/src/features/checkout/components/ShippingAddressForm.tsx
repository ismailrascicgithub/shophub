import {
  Box,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import {
  Controller,
  type Control,
} from 'react-hook-form'

import type {
  CheckoutFormValues,
} from '../checkoutSchema'

interface ShippingAddressFormProps {
  control: Control<CheckoutFormValues>
  disabled: boolean
}

export function ShippingAddressForm({
  control,
  disabled,
}: ShippingAddressFormProps) {
  return (
    <Paper variant="outlined" sx={{ p: 3 }}>
      <Stack spacing={3}>
        <Typography variant="h3">
          Shipping address
        </Typography>

        <Controller
          name="fullName"
          control={control}
          render={({ field, fieldState }) => (
            <TextField
              {...field}
              label="Full name"
              autoComplete="name"
              disabled={disabled}
              error={Boolean(fieldState.error)}
              helperText={fieldState.error?.message}
            />
          )}
        />

        <Controller
          name="addressLine"
          control={control}
          render={({ field, fieldState }) => (
            <TextField
              {...field}
              label="Street address"
              autoComplete="street-address"
              disabled={disabled}
              error={Boolean(fieldState.error)}
              helperText={fieldState.error?.message}
            />
          )}
        />

        <Box
          sx={{
            display: 'grid',
            gap: 2,
            gridTemplateColumns: {
              xs: '1fr',
              sm: '1fr 1fr',
            },
          }}
        >
          <Controller
            name="city"
            control={control}
            render={({ field, fieldState }) => (
              <TextField
                {...field}
                label="City"
                autoComplete="address-level2"
                disabled={disabled}
                error={Boolean(fieldState.error)}
                helperText={fieldState.error?.message}
              />
            )}
          />

          <Controller
            name="postalCode"
            control={control}
            render={({ field, fieldState }) => (
              <TextField
                {...field}
                label="Postal code"
                autoComplete="postal-code"
                disabled={disabled}
                error={Boolean(fieldState.error)}
                helperText={fieldState.error?.message}
              />
            )}
          />
        </Box>

        <Controller
          name="country"
          control={control}
          render={({ field, fieldState }) => (
            <TextField
              {...field}
              label="Country"
              autoComplete="country-name"
              disabled={disabled}
              error={Boolean(fieldState.error)}
              helperText={fieldState.error?.message}
            />
          )}
        />
      </Stack>
    </Paper>
  )
}