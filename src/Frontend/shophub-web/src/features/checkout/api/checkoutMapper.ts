import type {
  CheckoutFormValues,
} from '../checkoutSchema'

import type {
  CreateOrderRequest,
} from '../../orders/types/order.types'

export function mapCheckoutRequest(
  checkoutId: string,
  values: CheckoutFormValues,
): CreateOrderRequest {
  return {
    checkoutId,

    shippingAddress: [
      values.fullName,
      values.addressLine,
      `${values.postalCode} ${values.city}`,
      values.country,
    ].join(', '),

    simulatePaymentFailure:
      values.paymentOutcome === 'failure',
  }
}