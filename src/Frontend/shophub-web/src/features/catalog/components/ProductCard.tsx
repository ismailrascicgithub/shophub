import {
  Button,
  Card,
  CardActions,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

import { Link as RouterLink } from 'react-router-dom'

import { ProductImage } from './ProductImage'
import { formatCurrency } from '../../../utils/formatCurrency'

import type {
  Product,
} from '../types/catalog.types'

interface ProductCardProps {
  product: Product
}

export function ProductCard({
  product,
}: ProductCardProps) {
  return (
    <Card
      sx={{
        height: '100%',
        display: 'flex',
        flexDirection: 'column',

        transition: 'box-shadow 150ms ease',

        '&:hover': {
          boxShadow: 3,
        },
      }}
    >
      <ProductImage
        imageUrl={product.imageUrl}
        name={product.name}
      />

      <CardContent sx={{ flexGrow: 1 }}>
        <Stack spacing={1}>
          <Typography
            variant="caption"
            color="text.secondary"
          >
            {product.categoryName}
          </Typography>

          <Typography
            component="h2"
            variant="h6"
            sx={{
              fontWeight: 600,
              overflowWrap: 'anywhere',
            }}
          >
            {product.name}
          </Typography>

          <Typography
            variant="h6"
            color="primary"
            sx={{ fontWeight: 700 }}
          >
            {formatCurrency(product.price)}
          </Typography>
        </Stack>
      </CardContent>

      <CardActions sx={{ p: 2, pt: 0 }}>
        <Button
          fullWidth
          component={RouterLink}
          to={`/products/${product.id}`}
          variant="outlined"
        >
          View details
        </Button>
      </CardActions>
    </Card>
  )
}