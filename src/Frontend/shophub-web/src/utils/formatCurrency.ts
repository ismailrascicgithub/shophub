import { environment } from '../config/environment'

export function formatCurrency(
  amount: number,
  currency = environment.storeCurrency,
): string {
  return new Intl.NumberFormat('en-IE', {
    style: 'currency',
    currency,
  }).format(amount)
}