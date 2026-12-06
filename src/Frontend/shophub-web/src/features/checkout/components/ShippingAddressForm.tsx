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
  disabled?: boolean
}

export function ShippingAddressForm({
  control,
  disabled = false,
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
              fullWidth
              required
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
              fullWidth
              required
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
                fullWidth
                required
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
                fullWidth
                required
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
              fullWidth
              required
              disabled={disabled}
              error={Boolean(fieldState.error)}
              helperText={fieldState.error?.message}
            />
          )}
        />

        <Controller
          name="phoneNumber"
          control={control}
          render={({ field, fieldState }) => (
            <TextField
              {...field}
              label="Phone number"
              type="tel"
              autoComplete="tel"
              placeholder="+387 61 000 000"
              fullWidth
              required
              disabled={disabled}
              error={Boolean(fieldState.error)}
              helperText={
                fieldState.error?.message ??
                'Phone number for delivery contact.'
              }
            />
          )}
        />
      </Stack>
    </Paper>
  )
}