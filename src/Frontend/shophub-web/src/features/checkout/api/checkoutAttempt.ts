import type { CreateOrderRequest } from '../../orders/types/order.types'

interface CheckoutAttempt {
  expectedItems: CreateOrderRequest['expectedItems']
  checkoutId: string
  fingerprint: string
  orderId?: string
}

function storageKey(userId: string): string {
  return `shophub.checkout.${userId}`
}

export function readCheckoutAttempt(
  userId: string,
): CheckoutAttempt | null {
  const value = sessionStorage.getItem(
    storageKey(userId),
  )

  if (!value) {
    return null
  }

  try {
    const attempt = JSON.parse(value)

    if (
      typeof attempt.checkoutId === 'string' &&
      typeof attempt.fingerprint === 'string'
    ) {
      return attempt
    }
  } catch {
    // Invalid local checkout state.
  }

  sessionStorage.removeItem(storageKey(userId))

  return null
}

export async function createFingerprint(
  value: string,
): Promise<string> {
  const bytes = new TextEncoder().encode(value)

  const digest = await crypto.subtle.digest(
    'SHA-256',
    bytes,
  )

  return Array.from(new Uint8Array(digest))
    .map((byte) =>
      byte.toString(16).padStart(2, '0'),
    )
    .join('')
}

export function saveCheckoutAttempt(
  userId: string,
  attempt: CheckoutAttempt,
): void {
  sessionStorage.setItem(
    storageKey(userId),
    JSON.stringify(attempt),
  )
}

export function clearCheckoutAttempt(
  userId: string,
): void {
  sessionStorage.removeItem(storageKey(userId))
}

export function associateCheckoutOrder(
  userId: string,
  orderId: string,
): void {
  const attempt = readCheckoutAttempt(userId)

  if (!attempt) {
    return
  }

  saveCheckoutAttempt(userId, {
    ...attempt,
    orderId,
  })
}
