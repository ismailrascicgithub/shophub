import {
  Button,
  Stack,
  Typography,
} from '@mui/material'

import { Link as RouterLink } from 'react-router-dom'

export function NotFoundPage() {
  return (
    <Stack
      spacing={3}
      sx={{
        alignItems: 'center',
        textAlign: 'center',
        py: 8,
      }}
    >
      <Typography
        color="primary"
        sx={{
          fontSize: '5rem',
          fontWeight: 700,
        }}
      >
        404
      </Typography>

      <Typography variant="h2">
        Page not found
      </Typography>

      <Typography color="text.secondary">
        The requested page does not exist.
      </Typography>

      <Button
        component={RouterLink}
        to="/"
        variant="contained"
      >
        Back to home
      </Button>
    </Stack>
  )
}