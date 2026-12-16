import { createContext, useContext } from 'react'
import type { Credentials, OnboardingResponse, Profile, VerificationStep } from './api'

export interface Onboarding {
  email: string
  token: string
  expiresAt: number
  step: VerificationStep
  phoneNumber?: string
}

interface AuthContextValue {
  status: 'checking' | 'anonymous' | 'authenticated' | 'unavailable'
  profile: Profile | null
  accessToken: string | null
  sessionNotice: string | undefined
  onboarding: Onboarding | null
  onboardingEnd: { email: string; notice: string } | null
  signIn(credentials: Credentials): Promise<void>
  signOut(): Promise<void>
  retrySession(): Promise<void>
  checkAdmin(): Promise<void>
  beginOnboarding(response: OnboardingResponse, email: string, phoneNumber?: string): VerificationStep
  advanceOnboarding(): void
  finishOnboarding(notice: string): void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth() {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('AuthProvider is required.')
  return auth
}
