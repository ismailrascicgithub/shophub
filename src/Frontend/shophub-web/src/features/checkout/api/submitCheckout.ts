import { ordersApi }
  from '../../orders/api/ordersApi'

import type {
  CheckoutFormValues,
} from '../checkoutSchema'

import { mapCheckoutRequest }
  from './checkoutMapper'

import {
  createFingerprint,
  readCheckoutAttempt,
  saveCheckoutAttempt,
  associateCheckoutOrder,
} from './checkoutAttempt'

export async function submitCheckout(
  userId: string,
  values: CheckoutFormValues,
) {
  const draftRequest = mapCheckoutRequest(
    '',
    values,
  )

  const fingerprint = await createFingerprint(
    JSON.stringify(draftRequest),
  )

  const existingAttempt =
    readCheckoutAttempt(userId)

  if (
    existingAttempt &&
    existingAttempt.fingerprint !== fingerprint
  ) {
    throw new Error(
      'A previous checkout attempt is unresolved. ' +
      'Retry using the original checkout information ' +
      'or check your order history before starting again.',
    )
  }

  const checkoutId =
    existingAttempt?.checkoutId ??
    crypto.randomUUID()

  saveCheckoutAttempt(userId, {
    checkoutId,
    fingerprint,
  })

  const request = mapCheckoutRequest(
    checkoutId,
    values,
  )

  const response =
    await ordersApi.createOrder(request)

  if (!response?.id) {
    throw new Error(
      'The order response did not contain an order identifier. ' +
      'Check your order history before starting another checkout.',
    )
  }

  associateCheckoutOrder(
    userId,
    response.id,
  )

  return {
    ...response,
    orderId: response.id,
  }
}