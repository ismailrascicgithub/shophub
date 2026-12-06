import {
  IconButton,
  Stack,
  Typography,
} from '@mui/material'

import AddIcon from '@mui/icons-material/Add'
import RemoveIcon from '@mui/icons-material/Remove'

interface QuantitySelectorProps {
  value: number
  min?: number
  max?: number
  disabled?: boolean
  onChange: (value: number) => void
}

export function QuantitySelector({
  value,
  min = 1,
  max = 100,
  disabled = false,
  onChange,
}: QuantitySelectorProps) {
  return (
    <Stack
      direction="row"
      spacing={1}
      sx={{
        alignItems: 'center',
        border: 1,
        borderColor: 'divider',
        borderRadius: 2,
        width: 'fit-content',
      }}
    >
      <IconButton
        aria-label="Decrease quantity"
        disabled={disabled || value <= min}
        onClick={() => onChange(value - 1)}
      >
        <RemoveIcon />
      </IconButton>

      <Typography
        aria-live="polite"
        sx={{
          fontWeight: 600,
          minWidth: 24,
          textAlign: 'center',
        }}
      >
        {value}
      </Typography>

      <IconButton
        aria-label="Increase quantity"
        disabled={disabled || value >= max}
        onClick={() => onChange(value + 1)}
      >
        <AddIcon />
      </IconButton>
    </Stack>
  )
}