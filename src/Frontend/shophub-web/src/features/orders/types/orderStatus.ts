export function isTerminalOrderStatus(
  status: string,
): boolean {
  return (
    status === 'Confirmed' ||
    status === 'Cancelled'
  )
}

export function getOrderStatusLabel(
  status: string,
): string {
  switch (status) {
    case 'Pending':
      return 'Pending'

    case 'StockReserved':
      return 'Stock reserved'

    case 'PaymentProcessing':
      return 'Processing payment'

    case 'PaymentSucceeded':
      return 'Payment successful'

    case 'StockRejected':
      return 'Stock unavailable'

    case 'PaymentFailed':
      return 'Payment failed'

    case 'Compensating':
      return 'Releasing reservations'

    case 'Confirmed':
      return 'Confirmed'

    case 'Cancelled':
      return 'Cancelled'

    default:
      return 'Unknown status'
  }
}