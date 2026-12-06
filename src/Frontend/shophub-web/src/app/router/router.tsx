import { createBrowserRouter } from 'react-router-dom'

import { MainLayout } from '../../components/layout/MainLayout'

import { ProtectedRoute } from '../../auth/ProtectedRoute'
import { roles } from '../../auth/auth.types'

import { HomePage } from '../../pages/HomePage'
import { NotFoundPage } from '../../pages/NotFoundPage'

import { ProductsPage } from '../../features/catalog/pages/ProductsPage'
import { ProductDetailsPage } from '../../features/catalog/pages/ProductDetailsPage'

import { ProfilePage } from '../../features/profile/pages/ProfilePage'

import { BasketPage } from '../../features/basket/pages/BasketPage'

import { CheckoutPage } from '../../features/checkout/pages/CheckoutPage'

import { OrdersPage } from '../../features/orders/pages/OrdersPage'
import { OrderDetailsPage } from '../../features/orders/pages/OrderDetailsPage'

import { RequireAdmin } from '../../features/admin/routes/RequireAdmin';
import { AdminLayout } from '../../features/admin/layouts/AdminLayout';
import { AdminDashboardPage } from '../../features/admin/pages/AdminDashboardPage';
import { AdminCategoriesPage } from '../../features/admin/pages/AdminCategoriesPage';
import { AdminProductsPage } from '../../features/admin/pages/AdminProductsPage';
import { AdminInventoryPage } from '../../features/admin/pages/AdminInventoryPage';
import { AdminOrdersPage } from '../../features/admin/pages/AdminOrdersPage';
import { AdminOrderDetailsPage } from '../../features/admin/pages/AdminOrderDetailsPage';

import { RouteErrorPage } from './RouteErrorPage'

export const router = createBrowserRouter([
  {
    path: '/',
    element: <MainLayout />,
    errorElement: <RouteErrorPage />,

    children: [
      // Public routes
      {
        index: true,
        element: <HomePage />,
      },
      {
        path: 'products',
        element: <ProductsPage />,
      },
      {
        path: 'products/:id',
        element: <ProductDetailsPage />,
      },

      // Customer routes
      {
        element: (
          <ProtectedRoute
            requiredRole={roles.customer}
          />
        ),

        children: [
          {
            path: 'profile',
            element: <ProfilePage />,
          },
          {
            path: 'basket',
            element: <BasketPage />,
          },
          {
            path: 'checkout',
            element: <CheckoutPage />,
          },
          {
            path: 'orders',
            element: <OrdersPage />,
          },
          {
            path: 'orders/:id',
            element: <OrderDetailsPage />,
          },
        ],
      },

      // Administration routes
      {
        path: '/admin',
        element: <RequireAdmin />,
        children: [
          {
            element: <AdminLayout />,
            children: [
              {
                index: true,
                element: <AdminDashboardPage />,
              },
              {
                path: 'categories',
                element: <AdminCategoriesPage />,
              },
              {
                path: 'products',
                element: <AdminProductsPage />,
              },
              {
                path: 'inventory',
                element: <AdminInventoryPage />,
              },
              {
                path: 'orders',
                element: <AdminOrdersPage />,
              },
              {
                path: 'orders/:id',
                element: <AdminOrderDetailsPage />,
              },
            ],
          },
        ],
      },
      // Fallback route
      {
        path: '*',
        element: <NotFoundPage />,
      },
    ],
  },
])