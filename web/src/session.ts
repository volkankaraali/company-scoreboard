export type Session = {
  accessToken: string
  organizationName: string
  tenantId: string
  role: string
}

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5013'

let accessToken: string | null = null

export function getAccessToken(): string | null {
  return accessToken
}

export function setAccessToken(token: string | null): void {
  accessToken = token
}

export async function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
  const headers = new Headers(init.headers)
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`)
  }
  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  return fetch(`${apiBaseUrl}${path}`, {
    ...init,
    headers,
    credentials: 'include',
  })
}

export async function readSession(response: Response): Promise<Session | null> {
  if (!response.ok) {
    return null
  }
  const body: unknown = await response.json()
  if (
    typeof body !== 'object' ||
    body === null ||
    !('accessToken' in body) ||
    !('organizationName' in body) ||
    !('tenantId' in body) ||
    !('role' in body)
  ) {
    return null
  }
  const session = body as Session
  setAccessToken(session.accessToken)
  return session
}

export function inviteTokenFromLocation(): string | null {
  const value = new URLSearchParams(window.location.search).get('davet')
  return value && value.length > 0 ? value : null
}

export function inviteLink(token: string): string {
  return `${window.location.origin}/?davet=${encodeURIComponent(token)}`
}

export const roleLabels: Record<string, string> = {
  Owner: 'Sahip',
  Sales: 'Satış',
  Finance: 'Finans',
  Viewer: 'İzleyici',
}

export function roleLabel(role: string): string {
  return roleLabels[role] ?? role
}
