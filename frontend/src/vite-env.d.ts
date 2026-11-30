/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Origin that serves /auth/login. Local dev: https://localhost:5001. Empty when app and API share an origin. */
  readonly VITE_AUTH_ORIGIN?: string
}
