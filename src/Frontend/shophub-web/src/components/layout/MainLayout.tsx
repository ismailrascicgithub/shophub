import {
  Alert,
  Box,
  Container,
} from '@mui/material'

import { Outlet } from 'react-router-dom'

import { Header } from './Header'
import { Footer } from './Footer'
import { useAuth } from '../../auth/useAuth'

export function MainLayout() {
  const auth = useAuth()

  return (
    <Box
      sx={{
        minHeight: '100dvh',
        display: 'flex',
        flexDirection: 'column',
      }}
    >
      <Header />

      <Container
        component="main"
        maxWidth="xl"
        sx={{
          flexGrow: 1,
          py: { xs: 3, md: 5 },
        }}
      >
        {auth.error && (
          <Alert severity="warning" sx={{ mb: 3 }}>
            Sign-in is currently unavailable.
            You can still browse public products.
          </Alert>
        )}

        <Outlet />
      </Container>

      <Footer />
    </Box>
  )
}