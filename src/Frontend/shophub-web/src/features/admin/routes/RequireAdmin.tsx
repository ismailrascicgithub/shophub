import {
  Alert,
  Box,
  Button,
  CircularProgress,
  Stack,
  Typography,
} from '@mui/material';
import { Link, Outlet } from 'react-router-dom';
import { useAuth } from '../../../auth/useAuth';

export function RequireAdmin() {
  const {
    isInitialized,
    isAuthenticated,
    hasRole,
    login,
  } = useAuth();

  if (!isInitialized) {
    return (
      <Box
        sx={{
          minHeight: '60vh',
          display: 'grid',
          placeItems: 'center',
        }}
      >
        <CircularProgress />
      </Box>
    );
  }

  if (!isAuthenticated) {
    return (
      <Stack
        spacing={2}
        sx={{
          py: 8,
          alignItems: 'center',
        }}
      >
        <Typography variant="h5">
          Authentication required
        </Typography>

        <Button
          variant="contained"
          onClick={() => void login()}
        >
          Sign in
        </Button>
      </Stack>
    );
  }

  if (!hasRole('Admin')) {
    return (
      <Stack
        spacing={3}
        sx={{
          maxWidth: 600,
          mx: 'auto',
          py: 8,
        }}
      >
        <Alert severity="error">
          You do not have permission to access
          the administration panel.
        </Alert>

        <Button component={Link} to="/products">
          Return to catalog
        </Button>
      </Stack>
    );
  }

  return <Outlet />;
}