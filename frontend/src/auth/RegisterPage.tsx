import { ArrowRight } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { AuthLayout, Field, FormMessages, PasswordField } from '../components/AuthLayout'
import { readAuthError, registerAccount } from './api'
import { returnPath } from './navigation'
import { useAuth } from './session'

export function RegisterPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const { beginOnboarding } = useAuth()
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<string[]>([])
  const from = returnPath(location.state)

  if (import.meta.env.PROD) {
    return <AuthLayout title="Registration is closed" description="This private demo uses prepared test accounts.">
      <p className="auth-footer"><Link className="text-link" to="/login" state={{ from }}>Log in with a demo account</Link></p>
    </AuthLayout>
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const registration = {
      firstName: String(data.get('firstName')).trim(),
      lastName: String(data.get('lastName')).trim(),
      email: String(data.get('email')).trim(),
      phoneNumber: String(data.get('phoneNumber')).replace(/[\s()-]/g, ''),
      password: String(data.get('password')),
      confirmPassword: String(data.get('confirmPassword')),
    }

    if (!/^\+[1-9][0-9]{7,14}$/.test(registration.phoneNumber)) {
      setErrors(['Enter a phone number with its country code, such as +94.'])
      return
    }
    if (registration.password !== registration.confirmPassword) {
      setErrors(['The passwords do not match.'])
      return
    }

    setErrors([])
    setBusy(true)
    try {
      const response = await registerAccount(registration)
      if (!response.onboardingToken) {
        navigate('/login', { replace: true, state: { from, email: registration.email, notice: response.message } })
        return
      }

      const step = beginOnboarding(response, registration.email, registration.phoneNumber)
      navigate(`/verify/${step}`, { replace: true, state: { from } })
    } catch (error) {
      setErrors(readAuthError(error, 'Unable to create your account. Please try again.').messages)
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title="Create your account" description="Join ShareCircle to start sharing with your community.">
      <form className="auth-form" onSubmit={submit}>
        <FormMessages errors={errors} />
        <fieldset disabled={busy}>
          <div className="field-row">
            <Field label="First name" name="firstName" autoComplete="given-name" maxLength={100} required />
            <Field label="Last name" name="lastName" autoComplete="family-name" maxLength={100} required />
          </div>
          <Field label="Email address" name="email" type="email" placeholder="you@example.com" autoComplete="email" maxLength={256} required />
          <Field label="Phone number" name="phoneNumber" type="tel" autoComplete="tel" placeholder="+94 77 123 4567" maxLength={25} required />
          <PasswordField label="Password" name="password" autoComplete="new-password" minLength={8} maxLength={128} hint="At least 8 characters, with uppercase, lowercase, a number, and a symbol." required />
          <PasswordField label="Confirm password" name="confirmPassword" autoComplete="new-password" maxLength={128} required />
          <button className="button button-primary button-wide" type="submit" disabled={busy}>
            {busy ? 'Creating account…' : 'Create account'} <ArrowRight size={18} aria-hidden="true" />
          </button>
        </fieldset>
      </form>
      <p className="auth-footer">Already have an account? <Link className="text-link" to="/login" state={{ from }}>Log in</Link></p>
    </AuthLayout>
  )
}
