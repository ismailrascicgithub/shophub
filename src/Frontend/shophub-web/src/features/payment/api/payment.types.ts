export type PaymentStatus =
  | 'Pending'
  | 'Succeeded'
  | 'Failed'

export interface Payment {
  id: string
  orderId: string
  amount: number
  status: PaymentStatus
  transactionReference: string | null
  createdAt: string
  processedAt: string | null
}