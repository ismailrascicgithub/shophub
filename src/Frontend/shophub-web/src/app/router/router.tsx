import { lazy, Suspense, type ComponentType } from 'react'
import { LoadingState } from '../../components/common/LoadingState'
import { createBrowserRouter } from 'react-router-dom'

import { MainLayout } from '../../components/layout/MainLayout'

import { ProtectedRoute } from '../../auth/ProtectedRoute'
import { roles } from '../../auth/auth.types'

import { HomePage } from '../../pages/HomePage'
import { NotFoundPage } from '../../pages/NotFoundPage'

import { RequireAdmin } from '../../features/admin/routes/RequireAdmin'

import { RouteErrorPage } from './RouteErrorPage'

function lazyPage(load: () => Promise<ComponentType>) {
  const Page = lazy(async () => ({ default: await load() }))
  return (
    <Suspense fallback={<LoadingState message="Loading page..." />}>
      <Page />
    </Suspense>
  )
}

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
        element: lazyPage(() =>
          import('../../features/catalog/pages/ProductsPage').then(m => m.ProductsPage),
        ),
      },
      {
        path: 'products/:id',
        element: lazyPage(() =>
          import('../../features/catalog/pages/ProductDetailsPage').then(m => m.ProductDetailsPage),
        ),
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
            element: lazyPage(() =>
              import('../../features/profile/pages/ProfilePage').then(m => m.ProfilePage),
            ),
          },
          {
            path: 'basket',
            element: lazyPage(() =>
              import('../../features/basket/pages/BasketPage').then(m => m.BasketPage),
            ),
          },
          {
            path: 'checkout',
            element: lazyPage(() =>
              import('../../features/checkout/pages/CheckoutPage').then(m => m.CheckoutPage),
            ),
          },
          {
            path: 'orders',
            element: lazyPage(() =>
              import('../../features/orders/pages/OrdersPage').then(m => m.OrdersPage),
            ),
          },
          {
            path: 'orders/:id',
            element: lazyPage(() =>
              import('../../features/orders/pages/OrderDetailsPage').then(m => m.OrderDetailsPage),
            ),
          },
        ],
      },

      // Administration routes
      {
        path: '/admin',
        element: <RequireAdmin />,
        children: [
          {
            element: lazyPage(() =>
              import('../../features/admin/layouts/AdminLayout').then(m => m.AdminLayout),
            ),
            children: [
              {
                index: true,
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminDashboardPage').then(m => m.AdminDashboardPage),
                ),
              },
              {
                path: 'categories',
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminCategoriesPage').then(m => m.AdminCategoriesPage),
                ),
              },
              {
                path: 'products',
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminProductsPage').then(m => m.AdminProductsPage),
                ),
              },
              {
                path: 'inventory',
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminInventoryPage').then(m => m.AdminInventoryPage),
                ),
              },
              {
                path: 'orders',
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminOrdersPage').then(m => m.AdminOrdersPage),
                ),
              },
              {
                path: 'orders/:id',
                element: lazyPage(() =>
                  import('../../features/admin/pages/AdminOrderDetailsPage').then(m => m.AdminOrderDetailsPage),
                ),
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
