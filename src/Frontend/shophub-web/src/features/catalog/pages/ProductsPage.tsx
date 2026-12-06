import {
  Alert,
  Box,
  LinearProgress,
  Pagination,
  Stack,
  Typography,
} from '@mui/material'

import { useSearchParams } from 'react-router-dom'

import { useCategories, useProducts }
  from '../hooks/useCatalog'

import { ProductCard }
  from '../components/ProductCard'

import { ProductFiltersForm }
  from '../components/ProductFiltersForm'

import { ProductGridSkeleton }
  from '../components/ProductGridSkeleton'

import { ErrorState }
  from '../../../components/common/ErrorState'

import { EmptyState }
  from '../../../components/common/EmptyState'

const PAGE_SIZE = 12

function parsePage(value: string | null): number {
  const page = Number(value ?? '1')

  return Number.isSafeInteger(page) && page > 0
    ? page
    : 1
}

export function ProductsPage() {
  const [searchParams, setSearchParams] =
    useSearchParams()

  const search =
    searchParams.get('search') ?? ''

  const categoryId =
    searchParams.get('categoryId') ?? ''

  const page =
    parsePage(searchParams.get('page'))

  const categoriesQuery = useCategories()

  const productsQuery = useProducts({
    search,
    categoryId,
    page,
    pageSize: PAGE_SIZE,
  })

  function applyFilters(
    nextSearch: string,
    nextCategoryId: string,
  ) {
    const parameters = new URLSearchParams()

    if (nextSearch) {
      parameters.set('search', nextSearch)
    }

    if (nextCategoryId) {
      parameters.set(
        'categoryId',
        nextCategoryId,
      )
    }

    setSearchParams(parameters)
  }

  function changePage(nextPage: number) {
    const parameters =
      new URLSearchParams(searchParams)

    parameters.set('page', String(nextPage))

    setSearchParams(parameters)

    window.scrollTo({
      top: 0,
      behavior: 'smooth',
    })
  }

  const products =
    productsQuery.data?.items ?? []

  const totalCount =
    productsQuery.data?.totalCount ?? 0

  const totalPages =
    Math.max(
      1,
      Math.ceil(totalCount / PAGE_SIZE),
    )

  return (
    <Stack spacing={3}>
      <Box>
        <Typography variant="h1">
          Products
        </Typography>

        <Typography
          color="text.secondary"
          sx={{ mt: 1 }}
        >
          Explore our product collection.
        </Typography>
      </Box>

      {categoriesQuery.isError && (
        <Alert severity="warning">
          Categories could not be loaded.
          Product search is still available.
        </Alert>
      )}

      <ProductFiltersForm
        key={`${search}:${categoryId}`}
        search={search}
        categoryId={categoryId}
        categories={categoriesQuery.data ?? []}
        onApply={applyFilters}
        onReset={() => setSearchParams({})}
      />

      {productsQuery.isFetching &&
        !productsQuery.isPending && (
          <LinearProgress />
        )}

      {productsQuery.isPending ? (
        <ProductGridSkeleton />
      ) : productsQuery.isError ? (
        <ErrorState
          error={productsQuery.error}
          onRetry={() => {
            void productsQuery.refetch()
          }}
        />
      ) : (
        <>
          <Typography color="text.secondary">
            {totalCount} products found
          </Typography>

          {products.length === 0 ? (
            <EmptyState
              title="No products found"
              description="Try changing your search or category."
              actionLabel="Clear filters"
              onAction={() => setSearchParams({})}
            />
          ) : (
            <Box
              sx={{
                display: 'grid',
                gap: 3,

                opacity:
                  productsQuery.isPlaceholderData
                    ? 0.6
                    : 1,

                gridTemplateColumns: {
                  xs: '1fr',
                  sm: 'repeat(2, minmax(0, 1fr))',
                  md: 'repeat(3, minmax(0, 1fr))',
                  lg: 'repeat(4, minmax(0, 1fr))',
                },
              }}
            >
              {products.map((product) => (
                <ProductCard
                  key={product.id}
                  product={product}
                />
              ))}
            </Box>
          )}

          {totalPages > 1 && (
            <Pagination
              count={totalPages}
              page={Math.min(page, totalPages)}
              color="primary"
              disabled={productsQuery.isFetching}
              onChange={(_, nextPage) =>
                changePage(nextPage)
              }
              sx={{ alignSelf: 'center' }}
            />
          )}
        </>
      )}
    </Stack>
  )
}