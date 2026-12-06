import {
  Button,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import Inventory2OutlinedIcon
  from '@mui/icons-material/Inventory2Outlined'

interface EmptyStateProps {
  title: string
  description: string
  actionLabel?: string
  onAction?: () => void
}

export function EmptyState({
  title,
  description,
  actionLabel,
  onAction,
}: EmptyStateProps) {
  return (
    <Paper variant="outlined" sx={{ p: 5 }}>
      <Stack
        spacing={2}
        sx={{
          alignItems: 'center',
          textAlign: 'center',
        }}
      >
        <Inventory2OutlinedIcon
          color="disabled"
          sx={{ fontSize: 48 }}
        />

        <Typography variant="h3">
          {title}
        </Typography>

        <Typography color="text.secondary">
          {description}
        </Typography>

        {actionLabel && onAction && (
          <Button
            variant="outlined"
            onClick={onAction}
          >
            {actionLabel}
          </Button>
        )}
      </Stack>
    </Paper>
  )
}