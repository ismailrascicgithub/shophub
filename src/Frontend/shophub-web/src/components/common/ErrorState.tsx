import {
  Alert,
  AlertTitle,
  Button,
  Stack,
  Typography,
} from '@mui/material'

import { ApiError } from '../../api/ApiError'

interface ErrorStateProps {
  error: unknown
  onRetry?: () => void
}

export function ErrorState({
  error,
  onRetry,
}: ErrorStateProps) {
  const message =
    error instanceof Error
      ? error.message
      : 'An unexpected error occurred.'

  return (
    <Stack spacing={2} sx={{ py: 3 }}>
      <Alert severity="error">
        <AlertTitle>
          Something went wrong
        </AlertTitle>

        {message}

        {error instanceof ApiError &&
          error.correlationId && (
            <Typography
              variant="caption"
              sx={{
                display: 'block',
                mt: 1,
                overflowWrap: 'anywhere',
              }}
            >
              Reference: {error.correlationId}
            </Typography>
          )}
      </Alert>

      {onRetry && (
        <Button
          variant="outlined"
          onClick={onRetry}
          sx={{ alignSelf: 'flex-start' }}
        >
          Try again
        </Button>
      )}
    </Stack>
  )
}