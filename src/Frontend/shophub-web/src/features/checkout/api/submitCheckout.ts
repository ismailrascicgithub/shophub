import { ordersApi }
  from '../../orders/api/ordersApi'
import type { CreateOrderRequest } from '../../orders/types/order.types'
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
  clearCheckoutAttempt,
} from './checkoutAttempt'

export async function submitCheckout(
  userId: string,
  values: CheckoutFormValues,
  expectedItems: CreateOrderRequest['expectedItems'],
) {
  const existingAttempt = readCheckoutAttempt(userId)
  const snapshot = existingAttempt?.expectedItems ?? expectedItems

  const draftRequest = mapCheckoutRequest(
    '',
    values,
    snapshot,
  )

  const fingerprint = await createFingerprint(
    JSON.stringify(draftRequest),
  )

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
    expectedItems: snapshot,
  })

  const request = mapCheckoutRequest(
    checkoutId,
    values,
    snapshot,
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
        clearCheckoutAttempt(userId)
        return { orderId: existingOrderId }
      }
      clearCheckoutAttempt(userId)
    } else if (
      error instanceof ApiError &&
      (error.status === 400 || error.status === 422 || error.problem.type === 'urn:shophub:checkout:items-changed')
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

  // Only an uncertain POST outcome needs to keep the original checkout ID.
  clearCheckoutAttempt(userId)

  return { orderId }
}
