import { useState } from 'react'

import {
  AppBar,
  Box,
  Button,
  Container,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemText,
  Stack,
  Toolbar,
  Typography,
} from '@mui/material'

import MenuIcon from '@mui/icons-material/Menu'
import StorefrontIcon from '@mui/icons-material/Storefront'

import { Link as RouterLink } from 'react-router-dom'

import { useAuth } from '../../auth/useAuth'
import { roles } from '../../auth/auth.types'

export function Header() {
  const auth = useAuth()

  const [drawerOpen, setDrawerOpen] =
    useState(false)

  const navigation = [
    { label: 'Home', path: '/' },
    { label: 'Products', path: '/products' },

    ...(auth.hasRole(roles.customer)
      ? [{ label: 'Profile', path: '/profile' }]
      : []),

    ...(auth.hasRole(roles.admin)
      ? [{ label: 'Admin', path: '/admin' }]
      : []),
  ]

  return (
    <>
      <AppBar
        position="sticky"
        color="secondary"
        elevation={0}
      >
        <Container maxWidth="xl">
          <Toolbar disableGutters sx={{ gap: 2 }}>
            <IconButton
              color="inherit"
              aria-label="Open navigation"
              onClick={() => setDrawerOpen(true)}
              sx={{
                display: {
                  xs: 'inline-flex',
                  md: 'none',
                },
              }}
            >
              <MenuIcon />
            </IconButton>

            <Stack
              component={RouterLink}
              to="/"
              direction="row"
              spacing={1}
              sx={{
                alignItems: 'center',
                color: 'inherit',
                textDecoration: 'none',
              }}
            >
              <StorefrontIcon />

              <Typography
                variant="h6"
                sx={{ fontWeight: 700 }}
              >
                ShopHub
              </Typography>
            </Stack>

            <Stack
              direction="row"
              spacing={1}
              sx={{
                display: {
                  xs: 'none',
                  md: 'flex',
                },
              }}
            >
              {navigation.map((item) => (
                <Button
                  key={item.path}
                  component={RouterLink}
                  to={item.path}
                  color="inherit"
                >
                  {item.label}
                </Button>
              ))}
            </Stack>

            <Box sx={{ flexGrow: 1 }} />

            {auth.isInitialized &&
              !auth.error &&
              (auth.isAuthenticated ? (
                <Stack
                  direction="row"
                  spacing={2}
                  sx={{ alignItems: 'center' }}
                >
                  <Typography
                    variant="body2"
                    sx={{
                      display: {
                        xs: 'none',
                        sm: 'block',
                      },
                    }}
                  >
                    {auth.user?.firstName ||
                      auth.user?.username}
                  </Typography>

                  <Button
                    color="inherit"
                    onClick={() => void auth.logout()}
                  >
                    Sign out
                  </Button>
                </Stack>
              ) : (
                <Stack direction="row" spacing={1}>
                  <Button
                    color="inherit"
                    sx={{
                      display: {
                        xs: 'none',
                        sm: 'inline-flex',
                      },
                    }}
                    onClick={() => void auth.register()}
                  >
                    Register
                  </Button>

                  <Button
                    variant="contained"
                    onClick={() => void auth.login()}
                  >
                    Sign in
                  </Button>
                </Stack>
              ))}
          </Toolbar>
        </Container>
      </AppBar>

      <Drawer
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
      >
        <Box sx={{ width: 250, p: 2 }}>
          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
              mb: 2,
            }}
          >
            ShopHub
          </Typography>

          <List>
            {navigation.map((item) => (
              <ListItemButton
                key={item.path}
                component={RouterLink}
                to={item.path}
                onClick={() => setDrawerOpen(false)}
              >
                <ListItemText primary={item.label} />
              </ListItemButton>
            ))}

            {auth.isInitialized &&
              !auth.error &&
              !auth.isAuthenticated && (
                <ListItemButton
                  onClick={() => {
                    setDrawerOpen(false)
                    void auth.register()
                  }}
                >
                  <ListItemText primary="Register" />
                </ListItemButton>
              )}
          </List>
        </Box>
      </Drawer>
    </>
  )
}