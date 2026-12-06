import type { ReactNode } from 'react';
import { Box, Stack, Typography } from '@mui/material';

interface AdminPageHeaderProps {
  title: string;
  description: string;
  action?: ReactNode;
}

export function AdminPageHeader({
  title,
  description,
  action,
}: AdminPageHeaderProps) {
  return (
    <Stack
      direction={{ xs: 'column', sm: 'row' }}
      spacing={2}
      sx={{
        mb: 3,
        justifyContent: 'space-between',
        alignItems: {
          xs: 'stretch',
          sm: 'center',
        },
      }}
    >
      <Box>
        <Typography
          variant="h4"
          sx={{ fontWeight: 600 }}
        >
          {title}
        </Typography>

        <Typography color="text.secondary">
          {description}
        </Typography>
      </Box>

      {action}
    </Stack>
  );
}