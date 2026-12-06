import type { ReactNode } from 'react';
import {
  Alert,
  Box,
  Button,
  CircularProgress,
} from '@mui/material';

interface AdminQueryStateProps {
  isPending: boolean;
  error: Error | null;
  isEmpty?: boolean;
  emptyMessage?: string;
  onRetry: () => void;
  children: ReactNode;
}

export function AdminQueryState({
  isPending,
  error,
  isEmpty = false,
  emptyMessage = 'No records found.',
  onRetry,
  children,
}: AdminQueryStateProps) {
  if (isPending) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', py: 6 }}>
        <CircularProgress />
      </Box>
    );
  }

  if (error) {
    return (
      <Alert
        severity="error"
        action={
          <Button color="inherit" onClick={onRetry}>
            Retry
          </Button>
        }
      >
        {error.message}
      </Alert>
    );
  }

  if (isEmpty) {
    return <Alert severity="info">{emptyMessage}</Alert>;
  }

  return <>{children}</>;
}