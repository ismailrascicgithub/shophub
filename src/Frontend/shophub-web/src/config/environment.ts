import { z } from 'zod'

const environmentSchema = z.object({
  apiBaseUrl: z.url(),
  keycloakUrl: z.url(),
  keycloakRealm: z.string().min(1),
  keycloakClientId: z.string().min(1),
  storeCurrency: z.string().regex(/^[A-Z]{3}$/),
})

const configuration = environmentSchema.parse({
  apiBaseUrl:
    import.meta.env.VITE_API_BASE_URL ||
    'http://localhost:5000',

  keycloakUrl:
    import.meta.env.VITE_KEYCLOAK_URL ||
    'http://localhost:8080',

  keycloakRealm:
    import.meta.env.VITE_KEYCLOAK_REALM ||
    'shophub',

  keycloakClientId:
    import.meta.env.VITE_KEYCLOAK_CLIENT_ID ||
    'shophub-web',

  storeCurrency:
    import.meta.env.VITE_STORE_CURRENCY ||
    'BAM',
})

export const environment = Object.freeze({
  ...configuration,
  apiBaseUrl: configuration.apiBaseUrl.replace(/\/+$/, ''),
  keycloakUrl: configuration.keycloakUrl.replace(/\/+$/, ''),
})
