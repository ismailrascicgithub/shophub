import { keycloak } from './keycloak'

let refreshPromise: Promise<boolean> | undefined

export async function getAccessToken(
  forceRefresh = false,
): Promise<string | undefined> {
  if (!keycloak.authenticated) {
    return undefined
  }

  refreshPromise ??= keycloak
    .updateToken(forceRefresh ? -1 : 30)
    .finally(() => {
      refreshPromise = undefined
    })

  try {
    await refreshPromise

    return keycloak.token
  } catch {
    keycloak.clearToken()

    return undefined
  }
}