import {
  Alert,
  Button,
  CircularProgress,
  Container,
  Stack,
  Typography,
} from '@mui/material'

import { useAuth } from '../auth/useAuth'

export default function App() {
  const auth = useAuth()

  if (!auth.isInitialized) {
    return <CircularProgress />
  }

  if (auth.error) {
    return <Alert severity="error">{auth.error}</Alert>
  }

  return (
    <Container sx={{ py: 6 }}>
      <Stack spacing={2}>
        <Typography variant="h1">
          ShopHub Authentication
        </Typography>

        {auth.isAuthenticated ? (
          <>
            <Typography>
              Signed in as {auth.user?.username}
            </Typography>

            <Typography>
              Roles: {auth.user?.roles.join(', ')}
            </Typography>

            <Button
              variant="contained"
              onClick={() => void auth.logout()}
            >
              Sign out
            </Button>
          </>
        ) : (
          <>
            <Button
              variant="contained"
              onClick={() => void auth.login()}
            >
              Sign in
            </Button>

            <Button
              onClick={() => void auth.register()}
            >
              Register
            </Button>
          </>
        )}
      </Stack>
    </Container>
  )
}