import { environment } from '../config/environment'
import { getAccessToken } from '../auth/tokenManager'

import { ApiError } from './ApiError'

import type {
  ApiRequestOptions,
  ProblemDetails,
} from './api.types'

async function readProblem(
  response: Response,
): Promise<ProblemDetails> {
  try {
    const content: unknown = await response.json()

    if (
      content &&
      typeof content === 'object'
    ) {
      return content as ProblemDetails
    }
  } catch {
    // The response may not contain JSON.
  }

  return {
    status: response.status,
    title: response.statusText || 'Request failed',
  }
}

async function request<T>(
  path: string,
  options: ApiRequestOptions = {},
): Promise<T> {
  if (!path.startsWith('/api/')) {
    throw new Error('Invalid API request path.')
  }

  const {
    body,
    authentication = 'required',
    ...requestOptions
  } = options

  const headers = new Headers(requestOptions.headers)

  headers.set('Accept', 'application/json')

  headers.set(
    'X-Correlation-Id',
    crypto.randomUUID(),
  )

  if (body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  if (authentication !== 'none') {
    const token = await getAccessToken()

    if (token) {
      headers.set(
        'Authorization',
        `Bearer ${token}`,
      )
    } else if (authentication === 'required') {
      throw new ApiError(401, {
        title: 'Authentication required',
        detail: 'Please sign in to continue.',
      })
    }
  }

  let response: Response

  try {
    response = await fetch(
      `${environment.apiBaseUrl}${path}`,
      {
        ...requestOptions,
        headers,
        credentials: 'omit',
        cache: 'no-store',

        body:
          body === undefined
            ? undefined
            : JSON.stringify(body),
      },
    )
  } catch (error) {
    if (
      error instanceof Error &&
      error.name === 'AbortError'
    ) {
      throw error
    }

    throw new ApiError(0, {
      title: 'Connection error',
      detail: 'Unable to connect to ShopHub.',
    })
  }

  if (!response.ok) {
    throw new ApiError(
      response.status,
      await readProblem(response),
      response.headers.get('X-Correlation-Id')
      ?? undefined,
    )
  }

  if (response.status === 204) {
    return undefined as T
  }

  const content = await response.text()

  if (!content.trim()) {
    return undefined as T
  }

  return JSON.parse(content) as T
}

export const apiClient = {
  get<T>(
    path: string,
    options?: ApiRequestOptions,
  ) {
    return request<T>(path, {
      ...options,
      method: 'GET',
    })
  },

  post<T>(
    path: string,
    body: unknown,
    options?: ApiRequestOptions,
  ) {
    return request<T>(path, {
      ...options,
      method: 'POST',
      body,
    })
  },

  put<T>(
    path: string,
    body: unknown,
    options?: ApiRequestOptions,
  ) {
    return request<T>(path, {
      ...options,
      method: 'PUT',
      body,
    })
  },

  delete<T = void>(
    path: string,
    options?: ApiRequestOptions,
  ) {
    return request<T>(path, {
      ...options,
      method: 'DELETE',
    })
  },
}