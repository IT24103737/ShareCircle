import { ArrowRight } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { AuthLayout, Field, FormMessages, PasswordField } from '../components/AuthLayout'
import { readAuthError, resumeOnboarding } from './api'
import { authNavigation, returnPath } from './navigation'
import { useAuth } from './session'

export function LoginPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const { signIn, beginOnboarding } = useAuth()
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<string[]>([])
  const { email, notice } = authNavigation(location.state)
  const from = returnPath(location.state)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const credentials = { email: String(data.get('email')).trim(), password: String(data.get('password')) }
    setErrors([])
    setBusy(true)

    try {
      await signIn(credentials)
      navigate(from, { replace: true })
    } catch (error) {
      const failure = readAuthError(error, 'Unable to sign in. Please try again.')
      if (failure.verificationRequired) {
        try {
          const onboarding = await resumeOnboarding(credentials)
          const step = beginOnboarding(onboarding, credentials.email)
          navigate(`/verify/${step}`, { replace: true, state: { from } })
        } catch (resumeError) {
          setErrors(readAuthError(resumeError, 'Unable to resume verification. Please sign in again.').messages)
        }
      } else {
        setErrors(failure.messages)
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title="Welcome back" description="Log in to your ShareCircle account.">
      <form className="auth-form" onSubmit={submit}>
        <FormMessages errors={errors} notice={errors.length ? undefined : notice} />
        <fieldset disabled={busy}>
          <Field label="Email address" name="email" type="email" placeholder="you@example.com" autoComplete="username" defaultValue={email} maxLength={256} required />
          <PasswordField label="Password" name="password" placeholder="Enter your password" autoComplete="current-password" maxLength={128} required />
          <Link className="text-link form-secondary" to="/forgot-password" state={{ from, email }}>Forgot password?</Link>
          <button className="button button-primary button-wide" type="submit" disabled={busy}>
            {busy ? 'Logging in…' : 'Log in'} <ArrowRight size={18} aria-hidden="true" />
          </button>
        </fieldset>
      </form>
      {!import.meta.env.PROD && <p className="auth-footer">New to ShareCircle? <Link className="text-link" to="/register" state={{ from }}>Create an account</Link></p>}
    </AuthLayout>
  )
}
