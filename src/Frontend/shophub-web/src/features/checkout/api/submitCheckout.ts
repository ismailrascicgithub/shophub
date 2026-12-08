import { ordersApi }
  from '../../orders/api/ordersApi'
import { ApiError } from '../../../api/ApiError'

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
  clearCheckoutAttempt,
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

  let orderId: string | undefined
  try {
    const response = await ordersApi.createOrder(request)
    orderId = response?.id
  } catch (error) {
    if (
      error instanceof ApiError &&
      error.status === 409 &&
      error.problem.type === 'urn:shophub:checkout:basket-already-ordered'
    ) {
      const existingOrderId =
        'orderId' in error.problem ? error.problem.orderId : undefined
      if (typeof existingOrderId === 'string' && existingOrderId) {
        associateCheckoutOrder(userId, existingOrderId)
        return { orderId: existingOrderId }
      }
      clearCheckoutAttempt(userId)
    } else if (
      error instanceof ApiError &&
      (error.status === 400 || error.status === 422)
    ) {
      clearCheckoutAttempt(userId)
    }

    throw error
  }

  if (!orderId) {
    throw new Error(
      'The order response did not contain an order identifier. ' +
      'Check your order history before starting another checkout.',
    )
  }

  associateCheckoutOrder(
    userId,
    orderId,
  )

  return { orderId }
}
