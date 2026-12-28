import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, expect, it, vi } from 'vitest'
import { submitCheckout } from '../src/features/checkout/api/submitCheckout'
import { readCheckoutAttempt } from '../src/features/checkout/api/checkoutAttempt'
import type { CheckoutFormValues } from '../src/features/checkout/checkoutSchema'
import { environment } from '../src/config/environment'

vi.mock('../src/auth/tokenManager', () => ({ getAccessToken: async () => 'customer-token' }))

const server = setupServer()
const endpoint = environment.apiBaseUrl + '/api/orders'
const values: CheckoutFormValues = {
  fullName: 'Test Customer', addressLine: 'Test Street', city: 'Sarajevo',
  postalCode: '71000', country: 'BA', phoneNumber: '+38761123456', paymentOutcome: 'success',
}
const items = [{ productId: 'mouse', quantity: 1, unitPrice: 29.99 }]

beforeAll(() => server.listen({ onUnhandledFrame: 'error' }))
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

it('reuses the original checkout ID and prices after an uncertain POST', async () => {
  const requests: unknown[] = []
  server.use(http.post(endpoint, async ({ request }) => {
    requests.push(await request.json())
    return requests.length === 1 ? HttpResponse.error() : HttpResponse.json({ id: 'order' })
  }))
  await expect(submitCheckout('buyer', values, items)).rejects.toMatchObject({ status: 0 })
  const attempt = readCheckoutAttempt('buyer')
  expect(attempt?.checkoutId).toBeTruthy()
  expect(readCheckoutAttempt('other')).toBeNull()
  await expect(submitCheckout('buyer', values, [{ ...items[0], unitPrice: 50 }]))
    .resolves.toEqual({ orderId: 'order' })
  expect(requests).toHaveLength(2)
  expect(requests[0]).toMatchObject({ checkoutId: attempt?.checkoutId, expectedItems: items })
  expect(requests[1]).toEqual(requests[0])
  expect(readCheckoutAttempt('buyer')).toBeNull()
})

it('returns the existing order for an already ordered basket', async () => {
  server.use(http.post(endpoint, () => HttpResponse.json({
    type: 'urn:shophub:checkout:basket-already-ordered', orderId: 'existing',
  }, { status: 409 })))
  await expect(submitCheckout('buyer', values, items)).resolves.toEqual({ orderId: 'existing' })
  expect(readCheckoutAttempt('buyer')).toBeNull()
})

it('discards a rejected snapshot when the server detects a price change', async () => {
  server.use(http.post(endpoint, () => HttpResponse.json({
    type: 'urn:shophub:checkout:items-changed',
  }, { status: 409 })))
  await expect(submitCheckout('buyer', values, items)).rejects.toMatchObject({ status: 409 })
  expect(readCheckoutAttempt('buyer')).toBeNull()
})


it('maps simulated payment failure and authenticates the order request', async () => {
  const received = vi.fn()
  server.use(http.post(endpoint, async ({ request }) => {
    received(request.headers.get('Authorization'), await request.json())
    return HttpResponse.json({ id: 'pending' })
  }))
  await submitCheckout('buyer', { ...values, paymentOutcome: 'failure' }, items)
  expect(received).toHaveBeenCalledWith('Bearer customer-token', expect.objectContaining({
    paymentOutcome: 'Failure', expectedItems: items,
  }))
})
