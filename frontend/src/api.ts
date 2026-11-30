import type { Link, LinkInput, Me, Problem, Profile, PublicPage, Stats } from './types'

/**
 * Where sign-in starts. In local dev the API runs on its own HTTPS origin, because Google only
 * redirects back to the URI registered for it (https://localhost:5001/signin-google).
 * On AWS the app and API share one origin, so this is empty.
 */
export const authOrigin: string = import.meta.env.VITE_AUTH_ORIGIN ?? ''

export class ApiError extends Error {
  readonly problem: Problem

  constructor(problem: Problem) {
    super(problem.detail ?? `Request failed (${problem.status})`)
    this.problem = problem
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  // CSRF defence: the API refuses admin changes without this header.
  headers.set('X-Requested-With', 'taprakit')
  if (init.body !== undefined) headers.set('Content-Type', 'application/json')

  const response = await fetch(path, { ...init, headers, credentials: 'same-origin' })
  if (!response.ok) {
    const body = (await response.json().catch(() => ({}))) as Partial<Problem>
    throw new ApiError({ ...body, status: response.status })
  }
  return response.status === 204 ? (undefined as T) : ((await response.json()) as T)
}

const json = (body: unknown) => JSON.stringify(body)

export const api = {
  publicPage: () => request<PublicPage>('/api/public/page'),
  trackVisit: (src: string | null, referrer: string) =>
    request<{ source: string }>('/api/track/visit', { method: 'POST', body: json({ src, referrer }) }),

  me: () => request<Me>('/auth/me'),
  logout: () => request<void>('/auth/logout', { method: 'POST' }),

  links: () => request<Link[]>('/api/admin/links'),
  createLink: (input: LinkInput) => request<Link>('/api/admin/links', { method: 'POST', body: json(input) }),
  updateLink: (id: string, input: LinkInput) =>
    request<Link>(`/api/admin/links/${id}`, { method: 'PUT', body: json(input) }),
  setEnabled: (id: string, enabled: boolean) =>
    request<Link>(`/api/admin/links/${id}/enabled`, { method: 'PATCH', body: json({ enabled }) }),
  deleteLink: (id: string) => request<void>(`/api/admin/links/${id}`, { method: 'DELETE' }),
  reorder: (ids: string[]) => request<void>('/api/admin/links/order', { method: 'PUT', body: json({ ids }) }),

  profile: () => request<Profile>('/api/admin/profile'),
  updateProfile: (profile: Profile) =>
    request<Profile>('/api/admin/profile', { method: 'PUT', body: json(profile) }),

  stats: (from: string, to: string) => request<Stats>(`/api/admin/stats?from=${from}&to=${to}`),
}

/** First field error, or the problem's detail, phrased for a person. */
export function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    const fieldError = Object.values(error.problem.errors ?? {})[0]?.[0]
    if (fieldError) return fieldError
    if (error.problem.status === 401) return 'Your session ended. Sign in again.'
    return error.message
  }
  return 'Could not reach the server. Check that the API is running.'
}
