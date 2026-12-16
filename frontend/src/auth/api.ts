import axios from 'axios'

export interface Credentials {
  email: string
  password: string
}

export interface Registration extends Credentials {
  firstName: string
  lastName: string
  phoneNumber: string
  confirmPassword: string
}

export interface PasswordReset {
  email: string
  token: string
  newPassword: string
  confirmPassword: string
}

export interface OnboardingResponse {
  email?: string
  onboardingToken?: string
  onboardingExpiresAt?: string
  emailVerificationRequired: boolean
  phoneVerificationRequired: boolean
  message: string
}

export type VerificationStep = 'email' | 'phone'

export interface VerificationResponse {
  challengeId?: string
  expiresAt?: string
  accountVerified: boolean
  message: string
}

export interface Profile {
  userId: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
}

interface AccessSession {
  accessToken: string
  accessTokenExpiresAt: string
}

interface ApiProblem {
  message?: string
  errors?: string[] | Record<string, string[]>
  emailVerificationRequired?: boolean
  phoneVerificationRequired?: boolean
  retryAfterSeconds?: number
}

const api = axios.create({ baseURL: '/api', timeout: 15000 })
const browserHeaders = { 'X-ShareCircle-Browser': '1' }
let localCookieQueue: Promise<unknown> = Promise.resolve()
let pendingRefresh: Promise<AccessSession> | undefined

function withSessionLock<T>(operation: () => Promise<T>): Promise<T> {
  // A second tab must wait for the browser to apply the rotated cookie before it refreshes.
  if (navigator.locks) {
    return navigator.locks.request('sharecircle-browser-session', operation)
  }

  const next = localCookieQueue.then(operation)
  localCookieQueue = next.catch(() => undefined)
  return next
}

async function post<T>(path: string, body?: unknown, headers?: Record<string, string>): Promise<T> {
  const response = await api.post<T>(path, body, { headers })
  return response.data
}

export function startBrowserSession(credentials: Credentials) {
  return withSessionLock(() => post<AccessSession>('/auth/browser/login', credentials, browserHeaders))
}

export function refreshBrowserSession() {
  if (!pendingRefresh) {
    pendingRefresh = withSessionLock(() => post<AccessSession>('/auth/browser/refresh', undefined, browserHeaders))
      .finally(() => { pendingRefresh = undefined })
  }

  return pendingRefresh
}

export function endBrowserSession() {
  return withSessionLock(() => post<void>('/auth/browser/logout', undefined, browserHeaders))
}

export async function fetchProfile(accessToken: string) {
  const response = await api.get<Profile>('/users/me', {
    headers: { Authorization: `Bearer ${accessToken}` },
  })
  return response.data
}

export async function verifyAdminAccess(accessToken: string) {
  await api.get('/users/admin/check', { headers: { Authorization: `Bearer ${accessToken}` } })
}

export function registerAccount(registration: Registration) {
  return post<OnboardingResponse>('/auth/register', registration)
}

export function resumeOnboarding(credentials: Credentials) {
  return post<OnboardingResponse>('/auth/onboarding/resume', credentials)
}

export function sendVerificationCode(step: VerificationStep, token: string) {
  return post<VerificationResponse>(`/auth/verification/${step}/send`, undefined, { 'X-Onboarding-Token': token })
}

export function verifyCode(step: VerificationStep, token: string, challengeId: string, code: string) {
  return post<VerificationResponse>(`/auth/verification/${step}/verify`, { challengeId, code }, { 'X-Onboarding-Token': token })
}

export function requestPasswordReset(email: string) {
  return post<void>('/auth/password/forgot', { email })
}

export function resetPassword(request: PasswordReset) {
  return post<void>('/auth/password/reset', request)
}

export function readAuthError(error: unknown, fallback: string) {
  if (!axios.isAxiosError<ApiProblem>(error)) {
    return { messages: [fallback], status: undefined, verificationRequired: false, retryAfter: 0 }
  }

  const status = error.response?.status
  const details = error.response?.data
  const retryAfter = Number(details?.retryAfterSeconds ?? error.response?.headers['retry-after'] ?? 0) || 0
  const validation = Array.isArray(details?.errors) ? details.errors : Object.values(details?.errors ?? {}).flat()
  const message = details?.message ?? (status === 429
    ? 'Too many requests. Please wait a moment and try again.'
    : fallback)

  return {
    status,
    verificationRequired: status === 403 && Boolean(details?.emailVerificationRequired || details?.phoneVerificationRequired),
    retryAfter,
    messages: validation.length ? [...new Set(validation)] : [message],
  }
}
