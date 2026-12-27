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

export type PaymentOutcome =
  | 'Success'
  | 'Failure'

export interface ShippingAddress {
  fullName: string
  street: string
  city: string
  postalCode: string
  country: string
  phoneNumber: string
}

export interface OrderItem {
  id?: string
  productId: string
  productName: string
  unitPrice: number
  quantity: number
  totalPrice: number
}

export interface Order {
  id: string
  userId?: string
  checkoutId: string
  status: OrderStatus
  totalAmount: number
  currency: string
  shippingAddress: ShippingAddress
  items: OrderItem[]
  failureReason: string | null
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
  expectedItems: { productId: string; quantity: number; unitPrice: number }[]
  checkoutId: string
  shippingAddress: ShippingAddress
  paymentOutcome: PaymentOutcome
}

export type CreateOrderResponse = Order
