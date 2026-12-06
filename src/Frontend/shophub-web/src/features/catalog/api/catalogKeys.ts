import type {
  ProductFilters,
} from '../types/catalog.types'

export const catalogKeys = {
  all: ['catalog'] as const,

  categories: () =>
    [...catalogKeys.all, 'categories'] as const,

  products: () =>
    [...catalogKeys.all, 'products'] as const,

  productList: (filters: ProductFilters) =>
    [...catalogKeys.products(), 'list', filters] as const,

  productDetails: (productId: string) =>
    [...catalogKeys.products(), 'details', productId] as const,
}