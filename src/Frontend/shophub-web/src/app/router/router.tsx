import { createBrowserRouter } from 'react-router-dom'

import { MainLayout }
  from '../../components/layout/MainLayout'

import { ProtectedRoute }
  from '../../auth/ProtectedRoute'

import { roles } from '../../auth/auth.types'

import { HomePage }
  from '../../pages/HomePage'

import { NotFoundPage }
  from '../../pages/NotFoundPage'

import { PlaceholderPage }
  from '../../pages/PlaceholderPage'

import { ProductsPage }
  from '../../features/catalog/pages/ProductsPage'

import { ProductDetailsPage }
  from '../../features/catalog/pages/ProductDetailsPage'

import { ProfilePage }
  from '../../features/profile/pages/ProfilePage'

import { BasketPage }
  from '../../features/basket/pages/BasketPage'

import { CheckoutPage }
  from '../../features/checkout/pages/CheckoutPage'

import { OrderDetailsPage }
  from '../../features/orders/pages/OrderDetailsPage'

import { OrdersPage }
  from '../../features/orders/pages/OrdersPage'

import { RouteErrorPage }
  from './RouteErrorPage'

export const router = createBrowserRouter([
  {
    path: '/',
    element: <MainLayout />,
    errorElement: <RouteErrorPage />,

    children: [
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
        ],
      },

      {
        element: (
          <ProtectedRoute
            requiredRole={roles.admin}
          />
        ),

        children: [
          {
            path: 'admin',
            element: (
              <PlaceholderPage title="Administration" />
            ),
          },
        ],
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
        path: 'orders/:id',
        element: <OrderDetailsPage />,
      },
      {
        path: 'orders',
        element: <OrdersPage />,
      },
      {
        path: '*',
        element: <NotFoundPage />,
      },
    ],
  },
])