import {
  Box,
  Button,
  Card,
  CardActions,
  CardContent,
  Typography,
} from '@mui/material';
import CategoryIcon from '@mui/icons-material/Category';
import Inventory2Icon from '@mui/icons-material/Inventory2';
import InventoryIcon from '@mui/icons-material/Inventory';
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong';
import { Link } from 'react-router-dom';
import { AdminPageHeader } from '../components/AdminPageHeader';

const modules = [
  {
    title: 'Categories',
    description: 'Create and maintain product categories.',
    path: '/admin/categories',
    icon: CategoryIcon,
  },
  {
    title: 'Products',
    description: 'Manage product information, prices and availability.',
    path: '/admin/products',
    icon: Inventory2Icon,
  },
  {
    title: 'Inventory',
    description: 'Monitor available and reserved stock.',
    path: '/admin/inventory',
    icon: InventoryIcon,
  },
  {
    title: 'Orders',
    description: 'Review customer orders and checkout status.',
    path: '/admin/orders',
    icon: ReceiptLongIcon,
  },
];

export function AdminDashboardPage() {
  return (
    <>
      <AdminPageHeader
        title="Dashboard"
        description="Manage your ShopHub store."
      />

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            sm: 'repeat(2, minmax(0, 1fr))',
            xl: 'repeat(4, minmax(0, 1fr))',
          },
          gap: 2,
        }}
      >
        {modules.map(({ title, description, path, icon: Icon }) => (
          <Card key={path} variant="outlined">
            <CardContent>
              <Icon color="primary" sx={{ fontSize: 36, mb: 2 }} />

              <Typography variant="h6" gutterBottom>
                {title}
              </Typography>

              <Typography color="text.secondary">
                {description}
              </Typography>
            </CardContent>

            <CardActions>
              <Button component={Link} to={path}>
                Manage {title.toLowerCase()}
              </Button>
            </CardActions>
          </Card>
        ))}
      </Box>
    </>
  );
}