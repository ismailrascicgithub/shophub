import Keycloak from 'keycloak-js'
import { environment } from '../config/environment'

export const keycloak = new Keycloak({
  url: environment.keycloakUrl,
  realm: environment.keycloakRealm,
  clientId: environment.keycloakClientId,
})

let initializationPromise: Promise<boolean> | undefined

export function initializeKeycloak(): Promise<boolean> {
  initializationPromise ??= keycloak.init({
    onLoad: 'check-sso',
    pkceMethod: 'S256',
    checkLoginIframe: false,
    silentCheckSsoRedirectUri:
      `${window.location.origin}/silent-check-sso.html`,
  })

  return initializationPromise
}