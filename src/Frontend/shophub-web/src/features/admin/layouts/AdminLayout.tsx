import { useState } from 'react';
import {
  AppBar,
  Box,
  Button,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Toolbar,
  Typography,
} from '@mui/material';
import DashboardIcon from '@mui/icons-material/Dashboard';
import CategoryIcon from '@mui/icons-material/Category';
import InventoryIcon from '@mui/icons-material/Inventory';
import Inventory2Icon from '@mui/icons-material/Inventory2';
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong';
import MenuIcon from '@mui/icons-material/Menu';
import {
  Link,
  NavLink,
  Outlet,
  useLocation,
} from 'react-router-dom';

const drawerWidth = 240;

const navigation = [
  {
    label: 'Dashboard',
    path: '/admin',
    icon: DashboardIcon,
  },
  {
    label: 'Categories',
    path: '/admin/categories',
    icon: CategoryIcon,
  },
  {
    label: 'Products',
    path: '/admin/products',
    icon: Inventory2Icon,
  },
  {
    label: 'Inventory',
    path: '/admin/inventory',
    icon: InventoryIcon,
  },
  {
    label: 'Orders',
    path: '/admin/orders',
    icon: ReceiptLongIcon,
  },
];

export function AdminLayout() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const location = useLocation();

  const navigationContent = (
    <Box>
      <Toolbar />

      <List sx={{ px: 1 }}>
        {navigation.map(({ label, path, icon: Icon }) => {
          const selected =
            path === '/admin'
              ? location.pathname === path
              : location.pathname === path ||
                location.pathname.startsWith(`${path}/`);

          return (
            <ListItemButton
              key={path}
              component={NavLink}
              to={path}
              selected={selected}
              onClick={() => setMobileOpen(false)}
              sx={{ borderRadius: 1, mb: 0.5 }}
            >
              <ListItemIcon>
                <Icon />
              </ListItemIcon>

              <ListItemText primary={label} />
            </ListItemButton>
          );
        })}
      </List>
    </Box>
  );

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh' }}>
      <AppBar
        position="fixed"
        sx={{ zIndex: (theme) => theme.zIndex.drawer + 1 }}
      >
        <Toolbar>
          <IconButton
            color="inherit"
            edge="start"
            aria-label="Open administration navigation"
            onClick={() => setMobileOpen((value) => !value)}
            sx={{ mr: 2, display: { md: 'none' } }}
          >
            <MenuIcon />
          </IconButton>

          <Typography
            variant="h6"
            noWrap
            sx={{ flexGrow: 1 }}
          >
            ShopHub Admin
          </Typography>

          <Button color="inherit" component={Link} to="/">
            Store
          </Button>
        </Toolbar>
      </AppBar>

      <Box
        component="nav"
        sx={{ width: { md: drawerWidth }, flexShrink: 0 }}
      >
        <Drawer
          variant="temporary"
          open={mobileOpen}
          onClose={() => setMobileOpen(false)}
          ModalProps={{ keepMounted: true }}
          sx={{
            display: { xs: 'block', md: 'none' },
            '& .MuiDrawer-paper': {
              width: drawerWidth,
            },
          }}
        >
          {navigationContent}
        </Drawer>

        <Drawer
          variant="permanent"
          open
          sx={{
            display: { xs: 'none', md: 'block' },
            '& .MuiDrawer-paper': {
              width: drawerWidth,
              boxSizing: 'border-box',
            },
          }}
        >
          {navigationContent}
        </Drawer>
      </Box>

      <Box
        component="main"
        sx={{
          flexGrow: 1,
          minWidth: 0,
          p: { xs: 2, md: 3 },
          bgcolor: 'background.default',
        }}
      >
        <Toolbar />
        <Outlet />
      </Box>
    </Box>
  );
}