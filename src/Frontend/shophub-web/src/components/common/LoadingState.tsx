import {
  CircularProgress,
  Stack,
  Typography,
} from '@mui/material'

interface LoadingStateProps {
  message?: string
}

export function LoadingState({
  message = 'Loading...',
}: LoadingStateProps) {
  return (
    <Stack
      role="status"
      spacing={2}
      sx={{
        alignItems: 'center',
        justifyContent: 'center',
        minHeight: 240,
        py: 4,
      }}
    >
      <CircularProgress />

      <Typography color="text.secondary">
        {message}
      </Typography>
    </Stack>
  )
}