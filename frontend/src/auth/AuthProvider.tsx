import { useCallback, useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import type { Credentials, OnboardingResponse, Profile } from './api'
import {
  endBrowserSession, fetchProfile, readAuthError, refreshBrowserSession,
  startBrowserSession, verifyAdminAccess,
} from './api'
import { AuthContext } from './session'
import type { Onboarding } from './session'

type SessionState =
  | { status: 'checking' | 'anonymous' | 'unavailable'; notice?: string }
  | { status: 'authenticated'; profile: Profile; accessToken: string; expiresAt: number }

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<SessionState>({ status: 'checking' })
  const [onboarding, setOnboarding] = useState<Onboarding | null>(null)
  const [onboardingEnd, setOnboardingEnd] = useState<{ email: string; notice: string } | null>(null)
  const generation = useRef(0)
  const manualChange = useRef(false)
  const channel = useRef<BroadcastChannel | null>(null)
  const invalidateSession = useCallback(() => { generation.current++ }, [])

  const retrySession = useCallback(async () => {
    if (manualChange.current) return

    const version = ++generation.current
    try {
      const access = await refreshBrowserSession()
      const profile = await fetchProfile(access.accessToken)
      if (version === generation.current) {
        setSession({
          status: 'authenticated', profile, accessToken: access.accessToken,
          expiresAt: Date.parse(access.accessTokenExpiresAt),
        })
      }
    } catch (error) {
      if (version === generation.current) {
        setSession({ status: readAuthError(error, '').status === 401 ? 'anonymous' : 'unavailable' })
      }
    }
  }, [])

  useEffect(() => {
    const startup = window.setTimeout(() => { void retrySession() }, 0)

    const updates = typeof BroadcastChannel === 'function' ? new BroadcastChannel('sharecircle-session') : null
    channel.current = updates
    if (updates) {
      updates.onmessage = ({ data }: MessageEvent<unknown>) => {
        if (manualChange.current) return

        if (data === 'signed-out') {
          invalidateSession()
          setSession({ status: 'anonymous', notice: 'You’ve been logged out.' })
          setOnboarding(null)
        } else if (data === 'signed-in') {
          setSession({ status: 'checking' })
          setOnboarding(null)
          void retrySession()
        }
      }
    }

    return () => {
      window.clearTimeout(startup)
      invalidateSession()
      updates?.close()
      channel.current = null
    }
  }, [invalidateSession, retrySession])

  const expiresAt = session.status === 'authenticated' ? session.expiresAt : null
  useEffect(() => {
    if (expiresAt === null || !Number.isFinite(expiresAt)) return

    const remaining = expiresAt - Date.now()
    const delay = remaining > 60000 ? remaining - 30000 : remaining + 250
    const timer = window.setTimeout(() => { void retrySession() }, Math.max(delay, 1000))
    const checkOnReturn = () => {
      if (!document.hidden && expiresAt - Date.now() <= 30000) void retrySession()
    }

    document.addEventListener('visibilitychange', checkOnReturn)
    window.addEventListener('pageshow', checkOnReturn)
    return () => {
      window.clearTimeout(timer)
      document.removeEventListener('visibilitychange', checkOnReturn)
      window.removeEventListener('pageshow', checkOnReturn)
    }
  }, [expiresAt, retrySession])

  async function signIn(credentials: Credentials) {
    manualChange.current = true
    const version = ++generation.current
    try {
      const access = await startBrowserSession(credentials)
      const profile = await fetchProfile(access.accessToken)
      if (version === generation.current) {
        setSession({
          status: 'authenticated', profile, accessToken: access.accessToken,
          expiresAt: Date.parse(access.accessTokenExpiresAt),
        })
        setOnboarding(null)
        channel.current?.postMessage('signed-in')
      }
    } finally {
      manualChange.current = false
    }
  }

  async function signOut() {
    manualChange.current = true
    const version = ++generation.current
    try {
      await endBrowserSession()
      if (version === generation.current) {
        setSession({ status: 'anonymous', notice: 'You’ve been logged out.' })
        setOnboarding(null)
        channel.current?.postMessage('signed-out')
      }
    } finally {
      manualChange.current = false
    }
  }

  function beginOnboarding(response: OnboardingResponse, email: string, phoneNumber?: string) {
    const expiresAt = Date.parse(response.onboardingExpiresAt ?? '')
    if (!response.onboardingToken || !Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      throw new Error('No active onboarding session was returned.')
    }

    const step = response.emailVerificationRequired ? 'email' : 'phone'
    setOnboardingEnd(null)
    setOnboarding({ email: response.email ?? email, token: response.onboardingToken, expiresAt, step, phoneNumber })
    return step
  }

  return (
    <AuthContext.Provider value={{
      status: session.status,
      profile: session.status === 'authenticated' ? session.profile : null,
      accessToken: session.status === 'authenticated' ? session.accessToken : null,
      sessionNotice: session.status === 'anonymous' ? session.notice : undefined,
      onboarding,
      onboardingEnd,
      signIn,
      signOut,
      retrySession,
      checkAdmin: async () => {
        if (session.status !== 'authenticated') throw new Error('Sign-in required.')
        await verifyAdminAccess(session.accessToken)
      },
      beginOnboarding,
      advanceOnboarding: () => setOnboarding((current) => current && { ...current, step: 'phone' }),
      finishOnboarding: (notice) => {
        if (onboarding) setOnboardingEnd({ email: onboarding.email, notice })
        setOnboarding(null)
      },
    }}>
      {children}
    </AuthContext.Provider>
  )
}
