import { expect, test, type Page } from '@playwright/test'

const mouse = '20000000-0000-0000-0000-000000000013'
const chair = '20000000-0000-0000-0000-000000000014'
const orderId = '32000000-0000-4000-8000-000000000001'
const address = {
  fullName: 'Demo Customer', street: 'First Street', city: 'Sarajevo',
  country: 'BA', postalCode: '71000', phoneNumber: '+38761123456',
}

async function store(page: Page) {
  // Replace the identity adapter in the test browser only. The app still uses AuthProvider.
  await page.route('**/src/auth/keycloak.ts*', route => route.fulfill({
    contentType: 'application/javascript',
    body: `
      export const keycloak = {
        authenticated: true, token: 'test-token', updateToken: async () => false,
        realmAccess: { roles: ['Customer'] },
        tokenParsed: { sub: 'buyer', given_name: 'Demo', family_name: 'Customer', preferred_username: 'buyer' }
      }
      export const initializeKeycloak = async () => true
    `,
  }))
  const state = {
    available: 5,
    items: [{ id: 'original', productId: mouse, quantity: 1 }],
    version: '0000000000000001',
    active: [] as { orderId: string; basketVersion: string; productIds: string[]; awaitingPayment: boolean }[],
    purchases: [] as unknown[],
    writes: [] as string[],
    reads: 0,
  }
  await page.route(url => url.pathname.startsWith('/api/'), async route => {
    const req = route.request()
    const path = new URL(req.url()).pathname
    const method = req.method()
    if (method !== 'GET') state.writes.push(method + ' ' + path)
    if (path === '/api/basket' && method === 'GET') {
      state.reads++
      return route.fulfill({ json: { id: 'basket', items: state.items, version: state.version } })
    }
    if (path === '/api/basket' && method === 'DELETE') {
      state.items = []
      state.version = '0000000000000002'
      return route.fulfill({ status: 204 })
    }
    if (path.startsWith('/api/inventory/availability/')) {
      return route.fulfill({ json: { productId: path.split('/').pop(), availableQuantity: state.available } })
    }
    if (path === '/api/basket/items' && method === 'POST') {
      state.items = [{ id: 'replacement', ...req.postDataJSON() }]
      state.version = '0000000000000003'
      return route.fulfill({ status: 204 })
    }
    if (path === '/api/basket/items/' + mouse && method === 'PUT') {
      state.items[0].quantity = req.postDataJSON().quantity
      state.version = '0000000000000002'
      return route.fulfill({ status: 204 })
    }
    if (path === '/api/basket/items/' + mouse && method === 'DELETE') {
      state.items = []
      return route.fulfill({ status: 204 })
    }
    if (path.startsWith('/api/products/')) {
      const id = path.split('/').pop()
      return route.fulfill({ json: { id, name: id === mouse ? 'Mouse' : 'Office Chair', price: 25, isActive: true } })
    }
    if (path === '/api/orders/active-checkouts') return route.fulfill({ json: state.active })
    if (path === '/api/orders' && method === 'POST') {
      state.purchases.push(req.postDataJSON())
      return route.fulfill({ json: { id: orderId }, status: 201 })
    }
    if (path === '/api/orders/' + orderId || path === '/api/orders/' + state.active[0]?.orderId) {
      const now = new Date().toISOString()
      return route.fulfill({ json: {
        id: path.split('/').pop(), status: path.endsWith(orderId) ? 'Confirmed' : 'PaymentProcessing', createdAt: now, updatedAt: now,
        totalAmount: 25, currency: 'BAM', shippingAddress: address,
        items: [{ productId: mouse, productName: 'Mouse', quantity: 1, unitPrice: 25, totalPrice: 25 }],
      } })
    }
    if (path.startsWith('/api/payments/')) return route.fulfill({ status: 404 })
    return route.fulfill({ status: 500 })
  })
  return state
}

test('one remaining unit cannot be increased and a stock drop blocks checkout', async ({ page }) => {
  const state = await store(page)
  state.available = 1
  await page.goto('/basket')
  await expect(page.getByRole('button', { name: 'Increase quantity' })).toBeDisabled()
  state.available = 0
  await page.getByText('Proceed to checkout').click()
  await expect(page.getByText(/Some products are unavailable/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Place order' })).toBeDisabled()
  await page.getByText('Back to basket').click()
  await expect(page.getByText(/Out of stock/)).toBeVisible()
  await expect(page.getByText('Proceed to checkout')).toBeDisabled()
  await expect(page.getByRole('button', { name: 'Remove', exact: true })).toBeEnabled()
  expect(state.writes).toEqual([])
})

test('customer can reduce an excessive quantity until checkout is available', async ({ page }) => {
  const state = await store(page)
  state.available = 1
  state.items[0].quantity = 3
  await page.goto('/basket')
  await expect(page.getByText(/Only 1 in stock/)).toBeVisible()
  await expect(page.getByText('Proceed to checkout')).toBeDisabled()
  const decrease = page.getByRole('button', { name: 'Decrease quantity' })
  await decrease.click()
  await expect(page.getByLabel('My basket, 2 items')).toBeVisible()
  await decrease.click()
  await expect(page.getByText('Proceed to checkout')).toBeEnabled()
  await expect(page.getByRole('button', { name: 'Increase quantity' })).toBeDisabled()
})

test('customer cannot load the admin dashboard', async ({ page }) => {
  await store(page)
  const adminModules: string[] = []
  page.on('request', req => {
    if (req.url().includes('/features/admin/pages/')) adminModules.push(req.url())
  })
  await page.goto('/admin')
  await expect(page.getByText(/do not have permission/)).toBeVisible()
  expect(adminModules).toEqual([])
})

test('basket refreshes quantity and removes an item', async ({ page }) => {
  const state = await store(page)
  await page.goto('/basket')
  await page.getByRole('button', { name: 'Increase quantity' }).click()
  await expect(page.getByLabel('My basket, 2 items')).toBeVisible()
  await page.getByRole('button', { name: 'Remove', exact: true }).click()
  await expect(page.getByText('Your basket is empty')).toBeVisible()
  expect(state.writes).toEqual(['PUT /api/basket/items/' + mouse, 'DELETE /api/basket/items/' + mouse])
})

test('valid checkout submits one price snapshot and opens the order', async ({ page }) => {
  const state = await store(page)
  await page.goto('/basket')
  await page.getByText('Proceed to checkout').click()
  await page.getByLabel(/Street address/).fill(address.street)
  await page.getByLabel(/City/).fill(address.city)
  await page.getByLabel(/Postal code/).fill(address.postalCode)
  await page.getByLabel(/Country/).fill(address.country)
  await page.getByLabel(/Phone number/).fill(address.phoneNumber)
  await page.getByRole('button', { name: 'Place order' }).dblclick()
  await expect(page).toHaveURL('/orders/' + orderId)
  await expect(page.getByText('Confirmed', { exact: true }).first()).toBeVisible()
  expect(state.purchases).toEqual([{
    checkoutId: expect.any(String), shippingAddress: address, paymentOutcome: 'Success',
    expectedItems: [{ productId: mouse, quantity: 1, unitPrice: 25 }],
  }])
})

for (const [name, productId] of [['Mouse', mouse], ['Office Chair', chair]]) {
  test('confirmation refreshes the basket and displays the replacement ' + name, async ({ page }) => {
    const state = await store(page)
    state.active = [{ orderId, basketVersion: state.version, awaitingPayment: true, productIds: [mouse] }]
    await page.goto('/basket')
    await page.getByRole('button', { name: 'Clear basket' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Clear basket' }).click()
    await expect(page.getByText('Your basket is empty')).toBeVisible()
    await page.goto('/products/' + productId)
    await page.getByRole('button', { name: 'Add to basket' }).click()
    await page.getByText('View basket').click()
    await page.getByText('Proceed to checkout').click()
    await expect(page.getByRole('button', { name: 'Place new order' })).toBeVisible()
    if (productId === mouse) {
      await expect(page.getByText(/already in an order awaiting payment/)).toBeVisible()
    }

    // The API now reports the old order as confirmed. A second order owns the new version.
    state.active = [{ orderId: '32000000-0000-4000-8000-000000000002',
      basketVersion: state.version, awaitingPayment: true, productIds: [productId] }]
    const readsBefore = state.reads
    await page.goto('/orders/' + orderId)
    await expect(page.getByText('Confirmed', { exact: true }).first()).toBeVisible()
    await expect.poll(() => state.reads).toBeGreaterThan(readsBefore + 1)
    await page.getByLabel('My basket, 1 items').click()
    await expect(page.getByRole('link', { name, exact: true }).first()).toBeVisible()
    await page.getByText('Proceed to checkout').click()
    await expect(page.getByRole('button', { name: 'Continue existing order' })).toBeVisible()
    await page.getByRole('button', { name: 'Continue existing order' }).click()
    await expect(page).toHaveURL('/orders/' + state.active[0].orderId)
    expect(state.writes).toEqual(['DELETE /api/basket', 'POST /api/basket/items'])
  })
}
