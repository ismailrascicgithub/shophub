import {
  Box,
  Breadcrumbs,
  Chip,
  Divider,
  Link,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import {
  Link as RouterLink,
  useParams,
} from 'react-router-dom'

import { z } from 'zod'

import { useProduct } from '../hooks/useCatalog'

import { ProductImage }
  from '../components/ProductImage'

import { useAvailability }
  from '../../inventory/api/useAvailability'

import { LoadingState }
  from '../../../components/common/LoadingState'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { NotFoundPage }
  from '../../../pages/NotFoundPage'

import { formatCurrency }
  from '../../../utils/formatCurrency'

import { ApiError } from '../../../api/ApiError'

import { AddToBasket }
  from '../../basket/components/AddToBasket'

function ProductDetailsContent({
  productId,
}: {
  productId: string
}) {
  const productQuery = useProduct(productId)

  const availabilityQuery =
    useAvailability(productId)

  if (productQuery.isPending) {
    return (
      <LoadingState message="Loading product..." />
    )
  }

  if (productQuery.isError) {
    if (
      productQuery.error instanceof ApiError &&
      productQuery.error.status === 404
    ) {
      return <NotFoundPage />
    }

    return (
      <ErrorState
        error={productQuery.error}
        onRetry={() => {
          void productQuery.refetch()
        }}
      />
    )
  }

  const product = productQuery.data

  const availableQuantity =
    availabilityQuery.data?.availableQuantity

  return (
    <Stack spacing={3}>
      <Breadcrumbs aria-label="Breadcrumb">
        <Link component={RouterLink} to="/">
          Home
        </Link>

        <Link component={RouterLink} to="/products">
          Products
        </Link>

        <Typography color="text.primary">
          {product.name}
        </Typography>
      </Breadcrumbs>

      <Paper
        variant="outlined"
        sx={{ p: { xs: 2, md: 4 } }}
      >
        <Box
          sx={{
            display: 'grid',
            gap: 5,

            gridTemplateColumns: {
              xs: '1fr',
              md: '1fr 1fr',
            },
          }}
        >
          <Box
            sx={{
              borderRadius: 2,
              overflow: 'hidden',
            }}
          >
            <ProductImage
              imageUrl={product.imageUrl}
              name={product.name}
              height={380}
            />
          </Box>

          <Stack spacing={2}>
            <Typography color="text.secondary">
              {product.categoryName}
            </Typography>

            <Typography variant="h1">
              {product.name}
            </Typography>

            <Typography
              variant="caption"
              color="text.secondary"
            >
              SKU: {product.sku}
            </Typography>

            <Typography
              variant="h3"
              color="primary"
              sx={{ fontWeight: 700 }}
            >
              {formatCurrency(product.price)}
            </Typography>

            {availabilityQuery.isPending ? (
              <Typography color="text.secondary">
                Checking availability...
              </Typography>
            ) : availabilityQuery.isError ||
              typeof availableQuantity !== 'number' ? (
              <Chip
                label="Availability unknown"
                variant="outlined"
                sx={{ alignSelf: 'flex-start' }}
              />
            ) : availableQuantity > 0 ? (
              <Chip
                label="In stock"
                color="success"
                sx={{ alignSelf: 'flex-start' }}
              />
            ) : (
              <Chip
                label="Out of stock"
                color="error"
                sx={{ alignSelf: 'flex-start' }}
              />
            )}

            <Divider />

            <AddToBasket
              key={product.id}
              productId={product.id}
              isActive={product.isActive}
              availableQuantity={
                availabilityQuery.isSuccess &&
                !availabilityQuery.isFetching
                  ? availableQuantity
                  : undefined
              }
            />

            <Divider />

            <Typography variant="h6">
              Description
            </Typography>

            <Typography
              color="text.secondary"
              sx={{
                whiteSpace: 'pre-wrap',
                overflowWrap: 'anywhere',
              }}
            >
              {product.description ||
                'No description available.'}
            </Typography>
          </Stack>
        </Box>
      </Paper>
    </Stack>
  )
}

export function ProductDetailsPage() {
  const { id } = useParams()

  const result = z.guid().safeParse(id)

  if (!result.success) {
    return <NotFoundPage />
  }

  return (
    <ProductDetailsContent
      productId={result.data}
    />
  )
}