import {
  Alert,
  Box,
  Button,
  Card,
  Stack,
  Typography,
} from '@mui/material'

import DeleteIcon from '@mui/icons-material/Delete'

import { Link as RouterLink } from 'react-router-dom'

import { ProductImage }
  from '../../catalog/components/ProductImage'

import type { Product }
  from '../../catalog/types/catalog.types'

import type { BasketItem }
  from '../types/basket.types'

import { QuantitySelector }
  from './QuantitySelector'

import { formatCurrency }
  from '../../../utils/formatCurrency'

interface BasketItemCardProps {
  item: BasketItem
  product?: Product
  available?: number
  disabled: boolean
  onUpdate: (quantity: number) => void
  onRemove: () => void
}

export function BasketItemCard({
  item,
  product,
  available,
  disabled,
  onUpdate,
  onRemove,
}: BasketItemCardProps) {
  const subtotal =
    (Math.round((product?.price ?? 0) * 100) *
      item.quantity) / 100

  return (
    <Card sx={{ p: 2 }}>
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            sm: '120px minmax(0, 1fr)',
          },
          gap: 2,
        }}
      >
        <Box
          sx={{
            borderRadius: 2,
            overflow: 'hidden',
          }}
        >
          <ProductImage
            imageUrl={product?.imageUrl ?? null}
            name={product?.name ?? 'Unavailable product'}
            height={120}
          />
        </Box>

        <Stack spacing={2}>
          {product ? (
            <>
              <Typography
                component={RouterLink}
                to={`/products/${item.productId}`}
                variant="h6"
                color="text.primary"
                sx={{
                  textDecoration: 'none',
                  overflowWrap: 'anywhere',
                }}
              >
                {product.name}
              </Typography>

              <Typography color="text.secondary">
                {formatCurrency(product.price)} each
              </Typography>
            </>
          ) : (
            <Alert severity="warning">
              Product information is unavailable.
              Remove this item or try again later.
            </Alert>
          )}

          {product?.isActive && (available == null || available < item.quantity) && (
            <Alert severity="warning">
              {available == null ? 'Unable to verify stock. Try again later.'
                : available === 0 ? 'Out of stock. Remove this item to continue.'
                : 'Only ' + available + ' in stock. Reduce the quantity to continue.'}
            </Alert>
          )}

          {product && !product.isActive && (
            <Alert severity="warning">
              This product is no longer active.
            </Alert>
          )}

          <Stack
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            sx={{
              alignItems: {
                md: 'center',
              },
              justifyContent: 'space-between',
            }}
          >
            <QuantitySelector
              value={item.quantity}
              max={Math.min(99, available ?? 0)}
              disabled={
                disabled ||
                !product ||
                !product.isActive
              }
              onChange={onUpdate}
            />

            {product && (
              <Typography
                variant="h6"
                sx={{ fontWeight: 700 }}
              >
                {formatCurrency(subtotal)}
              </Typography>
            )}

            <Button
              color="error"
              startIcon={<DeleteIcon />}
              disabled={disabled}
              onClick={onRemove}
            >
              Remove
            </Button>
          </Stack>
        </Stack>
      </Box>
    </Card>
  )
}