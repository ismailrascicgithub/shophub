export type ServiceName =
  | 'identity'
  | 'catalog'
  | 'basket'
  | 'inventory'
  | 'order'
  | 'payment'

export interface ServiceResponse {
  service: string
  status: string
}

export async function getServiceStatus(
  service: ServiceName,
): Promise<ServiceResponse> {
  const response = await fetch(`/demo/${service}`, {
    signal: AbortSignal.timeout(5000),
    cache: 'no-store',
  })

  if (!response.ok) {
    throw new Error(
      `Request failed with status ${response.status}`,
    )
  }

  return response.json() as Promise<ServiceResponse>
}