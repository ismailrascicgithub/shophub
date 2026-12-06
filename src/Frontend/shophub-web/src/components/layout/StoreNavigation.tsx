import { useState } from 'react';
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
  Toolbar,
  Typography,
} from '@mui/material';
import MenuIcon from '@mui/icons-material/Menu';
import { Link } from 'react-router-dom';
import { useAuth } from '../../auth/useAuth';

export function StoreNavigation() {
  const [mobileOpen, setMobileOpen] = useState(false);

  const {
    isAuthenticated,
    isInitialized,
    hasRole,
    login,
    logout,
  } = useAuth();

  const isCustomer =
    isInitialized &&
    isAuthenticated &&
    hasRole('Customer');

  const isAdmin =
    isInitialized &&
    isAuthenticated &&
    hasRole('Admin');

  const links = [
    { label: 'Products', path: '/products' },

    ...(isCustomer
      ? [
          { label: 'Basket', path: '/basket' },
          { label: 'Orders', path: '/orders' },
          { label: 'Profile', path: '/profile' },
        ]
      : []),

    ...(isAdmin
      ? [
          {
            label: 'Administration',
            path: '/admin',
          },
        ]
      : []),
  ];

  function handleAuthentication() {
    if (!isInitialized) {
      return;
    }

    setMobileOpen(false);

    if (isAuthenticated) {
      void logout();
    } else {
      void login();
    }
  }

  return (
    <>
      <AppBar position="sticky">
        <Container maxWidth="xl">
          <Toolbar disableGutters>
            <IconButton
              color="inherit"
              aria-label="Open navigation"
              onClick={() => setMobileOpen(true)}
              sx={{
                display: {
                  xs: 'inline-flex',
                  md: 'none',
                },
                mr: 1,
              }}
            >
              <MenuIcon />
            </IconButton>

            <Typography
              component={Link}
              to="/"
              variant="h6"
              sx={{
                color: 'inherit',
                textDecoration: 'none',
                flexGrow: 1,
                fontWeight: 700,
              }}
            >
              ShopHub
            </Typography>

            <Box
              sx={{
                display: {
                  xs: 'none',
                  md: 'flex',
                },
                gap: 1,
              }}
            >
              {links.map((link) => (
                <Button
                  key={link.path}
                  color="inherit"
                  component={Link}
                  to={link.path}
                >
                  {link.label}
                </Button>
              ))}

              <Button
                color="inherit"
                disabled={!isInitialized}
                onClick={handleAuthentication}
              >
                {isAuthenticated
                  ? 'Sign out'
                  : 'Sign in'}
              </Button>
            </Box>
          </Toolbar>
        </Container>
      </AppBar>

      <Drawer
        open={mobileOpen}
        onClose={() => setMobileOpen(false)}
      >
        <Box sx={{ width: 260 }}>
          <Typography
            variant="h6"
            sx={{
              p: 2,
              fontWeight: 700,
            }}
          >
            ShopHub
          </Typography>

          <List>
            {links.map((link) => (
              <ListItemButton
                key={link.path}
                component={Link}
                to={link.path}
                onClick={() => setMobileOpen(false)}
              >
                <ListItemText primary={link.label} />
              </ListItemButton>
            ))}

            <ListItemButton
              disabled={!isInitialized}
              onClick={handleAuthentication}
            >
              <ListItemText
                primary={
                  isAuthenticated
                    ? 'Sign out'
                    : 'Sign in'
                }
              />
            </ListItemButton>
          </List>
        </Box>
      </Drawer>
    </>
  );
}