import {
  Badge,
  IconButton,
  Tooltip,
} from '@mui/material'

import ShoppingCartOutlinedIcon
  from '@mui/icons-material/ShoppingCartOutlined'

import {
  Link as RouterLink,
} from 'react-router-dom'

import { useBasket } from '../hooks/useBasket'

export function BasketIndicator() {
  const basketQuery = useBasket()

  const totalQuantity =
    basketQuery.data?.items.reduce(
      (total, item) => total + item.quantity,
      0,
    ) ?? 0

  return (
    <Tooltip title="My basket">
      <IconButton
        component={RouterLink}
        to="/basket"
        color="inherit"
        aria-label={
          basketQuery.isError
            ? 'My basket, quantity unavailable'
            : `My basket, ${totalQuantity} items`
        }
      >
        <Badge
          badgeContent={totalQuantity}
          color="primary"
          max={99}
          invisible={
            basketQuery.isPending ||
            basketQuery.isError
          }
        >
          <ShoppingCartOutlinedIcon />
        </Badge>
      </IconButton>
    </Tooltip>
  )
}