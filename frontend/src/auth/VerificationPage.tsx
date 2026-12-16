import { ArrowRight, Mail, Smartphone } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { AuthLayout, Field, FormMessages } from '../components/AuthLayout'
import { readAuthError, sendVerificationCode, verifyCode } from './api'
import type { VerificationStep } from './api'
import { returnPath } from './navigation'
import { useAuth } from './session'
import type { Onboarding } from './session'

export function VerificationRoute({ step }: { step: VerificationStep }) {
  const { onboarding, onboardingEnd } = useAuth()
  const location = useLocation()
  const from = returnPath(location.state)

  if (!onboarding) {
    return <Navigate to="/login" replace state={{ from, ...onboardingEnd,
      notice: onboardingEnd?.notice ?? 'Log in to continue verifying your account.' }} />
  }

  if (onboarding.step !== step) {
    return <Navigate to={`/verify/${onboarding.step}`} replace state={{ from }} />
  }

  return <VerificationPage key={step} onboarding={onboarding} from={from} />
}

function VerificationPage({ onboarding, from }: { onboarding: Onboarding; from: string }) {
  const { advanceOnboarding, finishOnboarding } = useAuth()
  const [challenge, setChallenge] = useState<{ id: string; expiresAt: number } | null>(null)
  const [code, setCode] = useState('')
  const [busy, setBusy] = useState<'send' | 'verify' | null>(null)
  const [errors, setErrors] = useState<string[]>([])
  const [now, setNow] = useState(() => Date.now())
  const [resendAt, setResendAt] = useState(0)
  const isEmail = onboarding.step === 'email'
  const destination = isEmail ? onboarding.email : onboarding.phoneNumber
    ? `your number ending in ${onboarding.phoneNumber.slice(-4)}` : 'your phone number'
  const cooldown = Math.max(0, Math.ceil((resendAt - now) / 1000))
  const expired = challenge && now >= challenge.expiresAt
  const Icon = isEmail ? Mail : Smartphone

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])

  if (now >= onboarding.expiresAt) {
    return <Navigate to="/login" replace state={{ from, email: onboarding.email, notice: 'Verification expired. Log in to resume.' }} />
  }

  function onFailure(error: unknown, fallback: string) {
    const failure = readAuthError(error, fallback)
    if (failure.status === 401) {
      finishOnboarding('Verification expired. Log in to resume.')
      return
    }
    if (failure.retryAfter > 0) setResendAt(Date.now() + failure.retryAfter * 1000)
    setErrors(failure.messages)
  }

  async function send() {
    setBusy('send')
    setErrors([])
    try {
      const result = await sendVerificationCode(onboarding.step, onboarding.token)
      if (!result.challengeId || !result.expiresAt) throw new Error('No verification challenge was returned.')
      setChallenge({ id: result.challengeId, expiresAt: Date.parse(result.expiresAt) })
      const sentAt = Date.now()
      setNow(sentAt)
      setResendAt(sentAt + 60000)
      setCode('')
    } catch (error) {
      onFailure(error, 'Unable to send a verification code. Please try again.')
    } finally {
      setBusy(null)
    }
  }

  async function verify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!challenge || expired) return

    setBusy('verify')
    setErrors([])
    try {
      const result = await verifyCode(onboarding.step, onboarding.token, challenge.id, code)
      if (result.accountVerified) {
        finishOnboarding('Your account is verified. You can now log in.')
      } else if (isEmail) {
        advanceOnboarding()
      } else {
        setErrors(['Verification is still incomplete. Log in again to continue.'])
      }
    } catch (error) {
      onFailure(error, 'Unable to verify this code. Please try again.')
    } finally {
      setBusy(null)
    }
  }

  return (
    <AuthLayout title={isEmail ? 'Verify your email' : 'Verify your phone'}
      description={challenge ? `Enter the six-digit code sent to ${destination}.` : `We’ll send a six-digit code to ${destination}.`}
      back={<div className="verification-step"><Icon size={17} aria-hidden="true" /> Step {isEmail ? '1' : '2'} of 2</div>}>
      <FormMessages errors={errors} notice={expired ? 'This code expired. Request a new one to continue.' : undefined} />
      {!challenge ? (
        <button className="button button-primary button-wide" type="button" onClick={send} disabled={Boolean(busy) || cooldown > 0}>
          {busy === 'send' ? 'Sending…' : cooldown > 0 ? `Try again in ${cooldown}s` : 'Send code'} <ArrowRight size={18} aria-hidden="true" />
        </button>
      ) : (
        <form className="auth-form" onSubmit={verify}>
          <fieldset disabled={Boolean(busy)}>
            <Field label="Verification code" inputMode="numeric" autoComplete="one-time-code" placeholder="000000" pattern="[0-9]{6}"
              value={code} onChange={(event) => setCode(event.target.value.replace(/\D/g, ''))} maxLength={6} required />
            <button className="button button-primary button-wide" type="submit" disabled={Boolean(expired) || code.length !== 6}>
              {busy === 'verify' ? 'Verifying…' : 'Verify code'} <ArrowRight size={18} aria-hidden="true" />
            </button>
            <button className="text-link resend-link" type="button" onClick={send} disabled={cooldown > 0}>
              {busy === 'send' ? 'Sending…' : cooldown > 0 ? `Resend in ${cooldown}s` : 'Resend code'}
            </button>
          </fieldset>
        </form>
      )}
      <p className="auth-footer"><Link className="text-link" to="/login" state={{ from, email: onboarding.email }}>Back to login</Link></p>
    </AuthLayout>
  )
}
