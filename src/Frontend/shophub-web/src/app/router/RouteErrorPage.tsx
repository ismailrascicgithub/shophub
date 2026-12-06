import {
  Button,
  Container,
  Stack,
  Typography,
} from '@mui/material'

import {
  isRouteErrorResponse,
  useRouteError,
} from 'react-router-dom'

export function RouteErrorPage() {
  const error = useRouteError()

  const status = isRouteErrorResponse(error)
    ? error.status
    : 500

  return (
    <Container
      maxWidth="sm"
      sx={{ py: 8 }}
    >
      <Stack
        spacing={3}
        sx={{
          alignItems: 'center',
        }}
      >
        <Typography
          variant="h1"
          color="primary"
        >
          {status}
        </Typography>

        <Typography
          variant="h3"
          sx={{
            textAlign: 'center',
          }}
        >
          Unable to display this page
        </Typography>

        <Typography
          color="text.secondary"
          sx={{
            textAlign: 'center',
          }}
        >
          Please return to the home page
          or try loading the application again.
        </Typography>

        <Button
          component="a"
          href="/"
          variant="contained"
        >
          Back to home
        </Button>
      </Stack>
    </Container>
  )
}