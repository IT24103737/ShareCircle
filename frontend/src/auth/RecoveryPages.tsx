import { ArrowRight } from 'lucide-react'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { AuthLayout, Field, FormMessages, PasswordField } from '../components/AuthLayout'
import { readAuthError, requestPasswordReset, resetPassword } from './api'
import { authNavigation, returnPath } from './navigation'

export function ForgotPasswordPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<string[]>([])
  const from = returnPath(location.state)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const email = String(new FormData(event.currentTarget).get('email')).trim()
    setErrors([])
    setBusy(true)
    try {
      await requestPasswordReset(email)
      navigate('/reset-password', { state: { from, email, notice: 'If this address can be recovered, we’ll email a reset code.' } })
    } catch (error) {
      setErrors(readAuthError(error, 'Unable to request a reset code. Please try again.').messages)
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title="Forgot your password?" description="Enter the email address you use for ShareCircle.">
      <form className="auth-form" onSubmit={submit}>
        <FormMessages errors={errors} />
        <fieldset disabled={busy}>
          <Field type="email" name="email" label="Email address" placeholder="you@example.com" autoComplete="email" defaultValue={authNavigation(location.state).email} maxLength={256} required />
          <button className="button button-primary button-wide" type="submit" disabled={busy}>
            {busy ? 'Requesting code…' : 'Send reset code'} <ArrowRight size={18} aria-hidden="true" />
          </button>
        </fieldset>
      </form>
      <p className="auth-footer"><Link className="text-link" to="/reset-password" state={{ from }}>I already have a code</Link><span aria-hidden="true"> · </span><Link className="text-link" to="/login" state={{ from }}>Back to login</Link></p>
    </AuthLayout>
  )
}

export function ResetPasswordPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<string[]>([])
  const { email, notice } = authNavigation(location.state)
  const from = returnPath(location.state)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const input = {
      email: String(data.get('email')).trim(), token: String(data.get('token')).trim(),
      newPassword: String(data.get('newPassword')), confirmPassword: String(data.get('confirmPassword')),
    }

    if (input.newPassword !== input.confirmPassword) {
      setErrors(['The passwords do not match.'])
      return
    }

    setErrors([])
    setBusy(true)
    try {
      await resetPassword(input)
      navigate('/login', { replace: true, state: { from, email: input.email, notice: 'Password updated. Log in with your new password.' } })
    } catch (error) {
      setErrors(readAuthError(error, 'Unable to reset your password. Please try again.').messages)
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title="Reset your password" description="Paste the code from your recovery email and choose a new password.">
      <form className="auth-form" onSubmit={submit}>
        <FormMessages errors={errors} notice={errors.length ? undefined : notice} />
        <fieldset disabled={busy}>
          <Field type="email" name="email" label="Email address" autoComplete="email" defaultValue={email} maxLength={256} required />
          <Field name="token" label="Reset code" placeholder="Paste your code" autoComplete="one-time-code" autoCapitalize="none" spellCheck={false} maxLength={2048} required />
          <PasswordField name="newPassword" label="New password" autoComplete="new-password" minLength={8} maxLength={128} hint="At least 8 characters, with uppercase, lowercase, a number, and a symbol." required />
          <PasswordField name="confirmPassword" label="Confirm password" autoComplete="new-password" maxLength={128} required />
          <button className="button button-primary button-wide" type="submit" disabled={busy}>
            {busy ? 'Updating password…' : 'Reset password'} <ArrowRight size={18} aria-hidden="true" />
          </button>
        </fieldset>
      </form>
      <p className="auth-footer"><Link className="text-link" to="/forgot-password" state={{ from, email }}>Request another code</Link></p>
    </AuthLayout>
  )
}
