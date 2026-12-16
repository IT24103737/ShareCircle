import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { AxiosError } from 'axios'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import App from './App'
import * as api from './auth/api'

vi.mock('./auth/api', async (importOriginal) => ({
  ...await importOriginal<typeof api>(),
  startBrowserSession: vi.fn(),
  refreshBrowserSession: vi.fn(),
  endBrowserSession: vi.fn(),
  fetchProfile: vi.fn(),
  verifyAdminAccess: vi.fn(),
  registerAccount: vi.fn(),
  resumeOnboarding: vi.fn(),
  sendVerificationCode: vi.fn(),
  verifyCode: vi.fn(),
  requestPasswordReset: vi.fn(),
  resetPassword: vi.fn(),
}))

const email = 'member@example.test'
const password = 'Example@123'
const profile = { userId: 'member', email, firstName: 'Sam', lastName: 'N', roles: ['User'] }

function expiresLater() {
  return new Date(Date.now() + 10 * 60000).toISOString()
}

function httpError(status: number, data = {}) {
  return Object.assign(new AxiosError(), { response: { status, data, headers: {} } })
}

function CurrentLocation() {
  const { pathname, search, hash } = useLocation()
  return <output data-testid="route">{pathname}{search}{hash}</output>
}

function open(entry: string | { pathname: string; state: unknown } = '/') {
  const user = userEvent.setup()
  render(<MemoryRouter initialEntries={[entry]}><App /><CurrentLocation /></MemoryRouter>)
  return user
}

async function fillLogin(user: ReturnType<typeof userEvent.setup>) {
  await user.type(await screen.findByLabelText('Email address'), email)
  await user.type(screen.getByLabelText('Password', { exact: true }), password)
  await user.click(screen.getByRole('button', { name: 'Log in' }))
}

beforeEach(() => {
  vi.resetAllMocks()
  vi.mocked(api.refreshBrowserSession).mockRejectedValue(httpError(401))
  vi.mocked(api.fetchProfile).mockResolvedValue(profile)
  vi.mocked(api.startBrowserSession).mockResolvedValue({ accessToken: 'memory-only', accessTokenExpiresAt: expiresLater() })
})

describe('ShareCircle browser authentication', () => {
  it('keeps the home page public', () => {
    open()
    expect(screen.getByRole('heading', { name: /share more.*waste less/i })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Get started' })).toHaveAttribute('href', '/register')
    expect(screen.getByRole('link', { name: 'Log in' })).toHaveAttribute('href', '/login')
  })

  it('redirects anonymous visitors and returns them to the intended page after login', async () => {
    const user = open('/dashboard?intent=offer#draft')
    await fillLogin(user)

    expect(await screen.findByRole('heading', { name: 'Welcome, Sam' })).toBeInTheDocument()
    expect(screen.getByTestId('route')).toHaveTextContent('/dashboard?intent=offer#draft')
    expect(api.fetchProfile).toHaveBeenCalledWith('memory-only')
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it('ignores a return destination outside the app', async () => {
    const user = open({ pathname: '/login', state: { from: '//outside.example/dashboard' } })
    await fillLogin(user)

    await screen.findByRole('heading', { name: 'Welcome, Sam' })
    expect(screen.getByTestId('route')).toHaveTextContent('/dashboard')
  })

  it('restores a browser session on entry and logs out through the API', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const user = open('/dashboard')

    await user.click(await screen.findByRole('button', { name: 'Log out' }))

    expect(await screen.findByText('You’ve been logged out.')).toBeInTheDocument()
    expect(api.fetchProfile).toHaveBeenCalledWith('restored')
    expect(api.endBrowserSession).toHaveBeenCalledOnce()
    expect(screen.queryByText(email)).not.toBeInTheDocument()
  })

  it('registers, verifies email then phone, and returns to login', async () => {
    vi.mocked(api.registerAccount).mockResolvedValue({
      email, emailVerificationRequired: true, phoneVerificationRequired: true,
      onboardingToken: 'onboarding', onboardingExpiresAt: expiresLater(), message: 'Verify your account.',
    })
    vi.mocked(api.sendVerificationCode)
      .mockResolvedValueOnce({ challengeId: 'email-challenge', expiresAt: expiresLater(), accountVerified: false, message: '' })
      .mockResolvedValueOnce({ challengeId: 'phone-challenge', expiresAt: expiresLater(), accountVerified: false, message: '' })
    vi.mocked(api.verifyCode)
      .mockResolvedValueOnce({ accountVerified: false, message: '' })
      .mockResolvedValueOnce({ accountVerified: true, message: '' })

    const user = open('/register')
    await user.type(await screen.findByLabelText('First name'), 'Sam')
    await user.type(screen.getByLabelText('Last name'), 'N')
    await user.type(screen.getByLabelText('Email address'), email)
    await user.type(screen.getByLabelText('Phone number'), '+94 77 123 4567')
    await user.type(screen.getByLabelText('Password', { exact: true }), password)
    await user.type(screen.getByLabelText('Confirm password'), password)
    await user.click(screen.getByRole('button', { name: 'Create account' }))

    for (const step of ['email', 'phone']) {
      expect(await screen.findByRole('heading', { name: `Verify your ${step}` })).toBeInTheDocument()
      await user.click(screen.getByRole('button', { name: 'Send code' }))
      await user.type(await screen.findByLabelText('Verification code'), '123456')
      await user.click(screen.getByRole('button', { name: 'Verify code' }))
      expect(api.verifyCode).toHaveBeenCalledWith(step, 'onboarding', `${step}-challenge`, '123456')
    }

    expect(await screen.findByText('Your account is verified. You can now log in.')).toBeInTheDocument()
    expect(api.registerAccount).toHaveBeenCalledWith(expect.objectContaining({ phoneNumber: '+94771234567' }))
    expect(sessionStorage.length).toBe(0)
  })

  it('resumes the unfinished verification step after valid credentials', async () => {
    vi.mocked(api.startBrowserSession).mockRejectedValue(httpError(403, { phoneVerificationRequired: true }))
    vi.mocked(api.resumeOnboarding).mockResolvedValue({
      email, emailVerificationRequired: false, phoneVerificationRequired: true,
      onboardingToken: 'new-onboarding', onboardingExpiresAt: expiresLater(), message: '',
    })
    const user = open('/login')
    await fillLogin(user)

    expect(await screen.findByRole('heading', { name: 'Verify your phone' })).toBeInTheDocument()
    expect(api.resumeOnboarding).toHaveBeenCalledWith({ email, password })
  })

  it('requests an email code and submits it with a new password', async () => {
    const user = open('/forgot-password')
    await user.type(await screen.findByLabelText('Email address'), email)
    await user.click(screen.getByRole('button', { name: 'Send reset code' }))
    expect(await screen.findByLabelText('Reset code')).toBeInTheDocument()
    expect(api.requestPasswordReset).toHaveBeenCalledWith(email)

    await user.type(screen.getByLabelText('Reset code'), 'email-reset-code')
    await user.type(screen.getByLabelText('New password'), password)
    await user.type(screen.getByLabelText('Confirm password'), password)
    await user.click(screen.getByRole('button', { name: 'Reset password' }))

    expect(await screen.findByText('Password updated. Log in with your new password.')).toBeInTheDocument()
    expect(api.resetPassword).toHaveBeenCalledWith({ email, newPassword: password, confirmPassword: password, token: 'email-reset-code' })
    expect(screen.getByTestId('route')).toHaveTextContent('/login')
  })

  it('gates admin routes by role and asks the API to confirm administrator access', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(api.fetchProfile).mockResolvedValue({ ...profile, roles: ['Admin'] })
    open('/admin')

    await waitFor(() => expect(api.verifyAdminAccess).toHaveBeenCalledWith('restored'))
    expect(await screen.findByText('Administrator access confirmed.')).toBeInTheDocument()
  })

  it('does not load admin data for a regular user', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    open('/admin')

    expect(await screen.findByRole('heading', { name: 'Administrator access required' })).toBeInTheDocument()
    expect(api.verifyAdminAccess).not.toHaveBeenCalled()
  })
})
