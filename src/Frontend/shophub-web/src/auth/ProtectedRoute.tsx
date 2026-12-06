import {
  Alert,
  Button,
  Stack,
  Typography,
} from '@mui/material'

import {
  Outlet,
  useLocation,
  Link as RouterLink,
} from 'react-router-dom'

import { useAuth } from './useAuth'
import type { Role } from './auth.types'

import { LoadingState }
  from '../components/common/LoadingState'

interface ProtectedRouteProps {
  requiredRole?: Role
}

export function ProtectedRoute({
  requiredRole,
}: ProtectedRouteProps) {
  const auth = useAuth()
  const location = useLocation()

  if (!auth.isInitialized) {
    return (
      <LoadingState message="Checking your session..." />
    )
  }

  if (auth.error) {
    return (
      <Alert severity="error">
        {auth.error}
      </Alert>
    )
  }

  if (!auth.isAuthenticated) {
    const returnTo =
      location.pathname +
      location.search +
      location.hash

    return (
      <Stack
        spacing={2}
        sx={{ alignItems: 'flex-start' }}
      >
        <Typography variant="h2">
          Sign in required
        </Typography>

        <Typography color="text.secondary">
          Please sign in to access this page.
        </Typography>

        <Button
          variant="contained"
          onClick={() => void auth.login(returnTo)}
        >
          Sign in
        </Button>
      </Stack>
    )
  }

  if (
    requiredRole &&
    !auth.hasRole(requiredRole)
  ) {
    return (
      <Stack
        spacing={2}
        sx={{ alignItems: 'flex-start' }}
      >
        <Alert severity="warning">
          You do not have permission to access this page.
        </Alert>

        <Button
          component={RouterLink}
          to="/"
          variant="outlined"
        >
          Back to home
        </Button>
      </Stack>
    )
  }

  return <Outlet />
}