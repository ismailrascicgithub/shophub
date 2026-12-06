export interface Category {
  id: string
  name: string
  description: string | null
  createdAt: string
}

export interface Product {
  id: string
  categoryId: string
  categoryName: string
  name: string
  description: string
  sku: string
  price: number
  imageUrl: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export interface PagedResponse<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface ProductFilters {
  search: string
  categoryId: string
  page: number
  pageSize: number
}