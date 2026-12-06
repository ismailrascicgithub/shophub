import {
  Alert,
  Stack,
  Typography,
} from '@mui/material'

interface PlaceholderPageProps {
  title: string
}

export function PlaceholderPage({
  title,
}: PlaceholderPageProps) {
  return (
    <Stack spacing={3}>
      <Typography variant="h2">
        {title}
      </Typography>

      <Alert severity="info">
        This feature is under development.
      </Alert>
    </Stack>
  )
}