import {
  Box,
  Button,
  Stack,
  Typography,
} from '@mui/material'

import ArrowForwardIcon
  from '@mui/icons-material/ArrowForward'

import { Link as RouterLink } from 'react-router-dom'

export function HomePage() {
  return (
    <Box
      sx={{
        bgcolor: '#dbeafe',
        borderRadius: 3,
        px: { xs: 3, md: 7 },
        py: { xs: 6, md: 10 },
      }}
    >
      <Stack
        spacing={3}
        sx={{
          alignItems: 'flex-start',
          maxWidth: 650,
        }}
      >
        <Typography
          component="h1"
          sx={{
            fontWeight: 700,
            color: '#172554',
            fontSize: {
              xs: '2rem',
              md: '3.5rem',
            },
            lineHeight: 1.15,
          }}
        >
          Discover your next favorite.
        </Typography>

        <Typography
          color="text.secondary"
          variant="h6"
        >
          Explore the ShopHub product collection
          and find something for every day.
        </Typography>

        <Button
          component={RouterLink}
          to="/products"
          variant="contained"
          size="large"
          endIcon={<ArrowForwardIcon />}
        >
          Browse products
        </Button>
      </Stack>
    </Box>
  )
}