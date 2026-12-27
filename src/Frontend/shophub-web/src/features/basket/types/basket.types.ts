export interface BasketItem {
  id: string
  productId: string
  quantity: number
}

export interface Basket {
  version: string | null
  id: string
  userId: string
  items: BasketItem[]
  createdAt: string
  updatedAt: string
}

export interface AddBasketItemRequest {
  productId: string
  quantity: number
}

export interface UpdateBasketItemRequest {
  quantity: number
}