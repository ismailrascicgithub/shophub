import type {
  CheckoutFormValues,
} from '../checkoutSchema'

import type {
  CreateOrderRequest,
} from '../../orders/types/order.types'

export function mapCheckoutRequest(
  checkoutId: string,
  values: CheckoutFormValues,
  expectedItems: CreateOrderRequest['expectedItems'],
): CreateOrderRequest {
  return {
    checkoutId,
    expectedItems,

    shippingAddress: {
      fullName: values.fullName.trim(),
      street: values.addressLine.trim(),
      city: values.city.trim(),
      postalCode: values.postalCode.trim(),
      country: values.country.trim(),
      phoneNumber: values.phoneNumber.trim(),
    },

    paymentOutcome:
      values.paymentOutcome === 'failure'
        ? 'Failure'
        : 'Success',
  }
}
