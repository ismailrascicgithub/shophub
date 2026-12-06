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

import {
  Link as RouterLink,
  useLocation,
} from 'react-router-dom'

import { useAuth } from '../../auth/useAuth'
import { roles } from '../../auth/auth.types'

import { BasketIndicator }
  from '../../features/basket/components/BasketIndicator'

export function Header() {
  const auth = useAuth()
  const location = useLocation()

  const [drawerOpen, setDrawerOpen] =
    useState(false)

  const isCustomer =
    auth.hasRole(roles.customer)

  const navigation = [
    { label: 'Home', path: '/' },
    { label: 'Products', path: '/products' },

    ...(isCustomer
      ? [
          { label: 'Orders', path: '/orders' },
          { label: 'Profile', path: '/profile' },
        ]
      : []),

    ...(auth.hasRole(roles.admin)
      ? [
          { label: 'Admin', path: '/admin' },
        ]
      : []),
  ]

  function signIn() {
    void auth.login(
      location.pathname +
      location.search +
      location.hash,
    )
  }

  function isSelected(path: string): boolean {
    return path === '/'
      ? location.pathname === '/'
      : (
          location.pathname === path ||
          location.pathname.startsWith(`${path}/`)
        )
  }

  return (
    <>
      <AppBar
        position="sticky"
        color="secondary"
        elevation={0}
      >
        <Container maxWidth="xl">
          <Toolbar disableGutters sx={{ gap: 1 }}>
            <IconButton
              color="inherit"
              aria-label="Open navigation"
              onClick={() => setDrawerOpen(true)}
              sx={{
                display: {
                  xs: 'inline-flex',
                  lg: 'none',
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
              <StorefrontIcon
                sx={{
                  display: {
                    xs: 'none',
                    sm: 'block',
                  },
                }}
              />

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
                ml: 2,
                display: {
                  xs: 'none',
                  lg: 'flex',
                },
              }}
            >
              {navigation.map((item) => (
                <Button
                  key={item.path}
                  component={RouterLink}
                  to={item.path}
                  color="inherit"
                  aria-current={
                    isSelected(item.path)
                      ? 'page'
                      : undefined
                  }
                  sx={{
                    bgcolor: isSelected(item.path)
                      ? 'rgba(255,255,255,0.12)'
                      : 'transparent',
                  }}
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
                  spacing={1}
                  sx={{
                    alignItems: 'center',
                  }}
                >
                  {isCustomer && <BasketIndicator />}

                  <Typography
                    variant="body2"
                    sx={{
                      display: {
                        xs: 'none',
                        md: 'block',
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
                    onClick={signIn}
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
                selected={isSelected(item.path)}
                onClick={() => setDrawerOpen(false)}
              >
                <ListItemText primary={item.label} />
              </ListItemButton>
            ))}

            {isCustomer && (
              <ListItemButton
                component={RouterLink}
                to="/basket"
                selected={isSelected('/basket')}
                onClick={() => setDrawerOpen(false)}
              >
                <ListItemText primary="Basket" />
              </ListItemButton>
            )}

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