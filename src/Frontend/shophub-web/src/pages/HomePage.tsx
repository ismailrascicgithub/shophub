import {
  Box,
  Button,
  Card,
  CardActionArea,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import ArrowForwardIcon
  from '@mui/icons-material/ArrowForward'

import CategoryOutlinedIcon
  from '@mui/icons-material/CategoryOutlined'

import { Link as RouterLink } from 'react-router-dom'

import {
  useCategories,
  useProducts,
} from '../features/catalog/hooks/useCatalog'

import { ProductCard }
  from '../features/catalog/components/ProductCard'

import { ProductGridSkeleton }
  from '../features/catalog/components/ProductGridSkeleton'

import { ErrorState }
  from '../components/common/ErrorState'

import { EmptyState }
  from '../components/common/EmptyState'

export function HomePage() {
  const categoriesQuery = useCategories()

  const productsQuery = useProducts({
    search: '',
    categoryId: '',
    page: 1,
    pageSize: 4,
  })

  return (
    <Stack spacing={6}>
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

      <Stack spacing={3}>
        <Typography variant="h2">
          Shop by category
        </Typography>

        {categoriesQuery.isPending ? (
          <Typography color="text.secondary">
            Loading categories...
          </Typography>
        ) : categoriesQuery.isError ? (
          <ErrorState
            error={categoriesQuery.error}
            onRetry={() => {
              void categoriesQuery.refetch()
            }}
          />
        ) : categoriesQuery.data.length === 0 ? (
          <EmptyState
            title="No categories available"
            description="Check back for new categories."
          />
        ) : (
          <Box
            sx={{
              display: 'grid',
              gap: 2,

              gridTemplateColumns: {
                xs: 'repeat(2, minmax(0, 1fr))',
                md: 'repeat(4, minmax(0, 1fr))',
              },
            }}
          >
            {categoriesQuery.data
              .slice(0, 8)
              .map((category) => (
                <Card key={category.id}>
                  <CardActionArea
                    component={RouterLink}
                    to={
                      `/products?categoryId=${
                        encodeURIComponent(category.id)
                      }`
                    }
                    sx={{ height: '100%' }}
                  >
                    <CardContent>
                      <Stack
                        spacing={2}
                        sx={{
                          alignItems: 'center',
                          textAlign: 'center',
                        }}
                      >
                        <CategoryOutlinedIcon
                          color="primary"
                          sx={{ fontSize: 36 }}
                        />

                        <Typography
                          sx={{ fontWeight: 600 }}
                        >
                          {category.name}
                        </Typography>
                      </Stack>
                    </CardContent>
                  </CardActionArea>
                </Card>
              ))}
          </Box>
        )}
      </Stack>

      <Stack spacing={3}>
        <Stack
          direction={{ xs: 'column', sm: 'row' }}
          spacing={2}
          sx={{
            justifyContent: 'space-between',
            alignItems: {
              sm: 'center',
            },
          }}
        >
          <Typography variant="h2">
            Explore products
          </Typography>

          <Button
            component={RouterLink}
            to="/products"
            endIcon={<ArrowForwardIcon />}
          >
            View all products
          </Button>
        </Stack>

        {productsQuery.isPending ? (
          <ProductGridSkeleton />
        ) : productsQuery.isError ? (
          <ErrorState
            error={productsQuery.error}
            onRetry={() => {
              void productsQuery.refetch()
            }}
          />
        ) : productsQuery.data.items.length === 0 ? (
          <EmptyState
            title="No products available"
            description="Check back for new products."
          />
        ) : (
          <Box
            sx={{
              display: 'grid',
              gap: 3,

              gridTemplateColumns: {
                xs: '1fr',
                sm: 'repeat(2, minmax(0, 1fr))',
                lg: 'repeat(4, minmax(0, 1fr))',
              },
            }}
          >
            {productsQuery.data.items.map((product) => (
              <ProductCard
                key={product.id}
                product={product}
              />
            ))}
          </Box>
        )}
      </Stack>
    </Stack>
  )
}