export type OrderStatus =
  | 'Pending'
  | 'StockReserved'
  | 'PaymentProcessing'
  | 'PaymentSucceeded'
  | 'StockRejected'
  | 'PaymentFailed'
  | 'Compensating'
  | 'Confirmed'
  | 'Cancelled'

export interface OrderItem {
  id: string
  productId: string
  productName: string
  unitPrice: number
  quantity: number
}

export interface Order {
  id: string
  userId: string
  status: OrderStatus
  totalAmount: number
  shippingAddress: string
  items: OrderItem[]
  createdAt: string
  updatedAt: string
}

export interface OrderSummary {
  id: string
  status: OrderStatus
  totalAmount: number
  currency: string
  itemCount: number
  createdAt: string
  updatedAt: string
}

export interface OrdersResponse {
  items: OrderSummary[]
}

export interface CreateOrderRequest {
  checkoutId: string
  shippingAddress: string
  simulatePaymentFailure: boolean
}

export interface CreateOrderResponse {
  orderId: string
}