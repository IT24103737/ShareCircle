import { ArrowRight, LogOut, UserRound } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, Navigate, Outlet, useLocation } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { returnPath } from '../auth/navigation'
import { useAuth } from '../auth/session'
import { Brand, FormMessages } from './AuthLayout'
import { getAdminDashboard, getMemberDashboard } from '../dashboard/api'
import type { AdminDashboard, MemberDashboard } from '../dashboard/api'
import '../dashboard/dashboard.css'
import { ModerationPanel } from '../dashboard/ModerationPanel'

export function HomePage() {
  const { status } = useAuth()
  const authenticated = status === 'authenticated'

  return (
    <div className="page">
      <header className="site-header">
        <Brand />
        <nav aria-label="Account" className="header-actions">
          <Link className="header-link" to="/listings">Browse items</Link>
          {authenticated ? <Link className="header-link" to="/dashboard">Dashboard</Link> : (
            <>
              <Link className="header-link" to="/login">Log in</Link>
              <Link className="button button-outline" to="/register">Join ShareCircle</Link>
            </>
          )}
        </nav>
      </header>
      <main className="hero-layout">
        <section className="hero-copy">
          <h1><span>Share more.</span><br /><em>Waste less.</em></h1>
          <p>Borrow, lend, donate, and exchange everyday things with people near you.</p>
          <Link className="button button-primary" to={authenticated ? '/dashboard' : '/register'}>
            {authenticated ? 'Open dashboard' : 'Get started'} <ArrowRight size={19} aria-hidden="true" />
          </Link>
          <Link className="text-link hero-browse-link" to="/listings">Browse listings <ArrowRight size={17} aria-hidden="true" /></Link>
        </section>
        <div className="community-photo hero-photo" role="img" aria-label="Neighbors sharing a toolbox over a garden fence" />
      </main>
    </div>
  )
}

export function GuestRoute() {
  const { status } = useAuth()
  const location = useLocation()
  if (status === 'checking') return <SessionStatus title="Checking your session…" />
  if (status === 'authenticated') return <Navigate to={returnPath(location.state)} replace />
  return <Outlet />
}

export function ProtectedRoute() {
  const { status, retrySession, sessionNotice } = useAuth()
  const location = useLocation()
  const [retrying, setRetrying] = useState(false)

  if (status === 'checking') return <SessionStatus title="Checking your session…" />
  if (status === 'unavailable') return <SessionStatus title="We couldn’t check your session">
    <button className="button button-primary" type="button" disabled={retrying} onClick={async () => {
      setRetrying(true)
      try { await retrySession() } finally { setRetrying(false) }
    }}>{retrying ? 'Checking…' : 'Try again'}</button>
  </SessionStatus>
  if (status === 'anonymous') {
    return <Navigate to="/login" replace state={{ from: `${location.pathname}${location.search}${location.hash}`, notice: sessionNotice }} />
  }
  return <Outlet />
}

function SessionStatus({ title, children }: { title: string; children?: React.ReactNode }) {
  return <div className="page">
    <header className="site-header"><Brand /></header>
    <main className="status-layout">
      <h1>{title}</h1>
      {children}
    </main>
  </div>
}

function AccountLayout() {
  const { signOut } = useAuth()
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<string[]>([])

  async function logout() {
    setErrors([])
    setBusy(true)
    try {
      await signOut()
    } catch (error) {
      setErrors(readAuthError(error, 'Unable to log out. Please try again.').messages)
    } finally {
      setBusy(false)
    }
  }

  return <div className="page">
    <header className="site-header">
      <Brand />
      <button className="button button-outline" type="button" onClick={logout} disabled={busy}>
        <LogOut size={17} aria-hidden="true" /> {busy ? 'Logging out…' : 'Log out'}
      </button>
    </header>
    <main className="account-layout">
      <FormMessages errors={errors} />
      <Outlet />
    </main>
  </div>
}

export { AccountLayout }

export function DashboardPage() {
  const { profile, accessToken } = useAuth()
  const [summary, setSummary] = useState<MemberDashboard | null>(null)
  const [summaryError, setSummaryError] = useState(false)
  useEffect(() => {
    let active = true
    if (accessToken) void getMemberDashboard(accessToken).then(
      result => { if (active) { setSummary(result); setSummaryError(false) } },
      () => { if (active) setSummaryError(true) },
    )
    return () => { active = false }
  }, [accessToken])
  if (!profile) return null

  return <>
    <h1>Welcome, {profile.firstName}</h1>
    <section className="account-card" aria-labelledby="profile-heading">
      <div className="account-icon"><UserRound size={24} aria-hidden="true" /></div>
      <h2 id="profile-heading">Your account</h2>
      <dl className="account-details">
        <div><dt>Name</dt><dd>{profile.firstName} {profile.lastName}</dd></div>
        <div><dt>Email</dt><dd>{profile.email}</dd></div>
      </dl>
      {profile.roles.includes('Admin') && <Link className="text-link" to="/admin">Administration <ArrowRight size={15} aria-hidden="true" /></Link>}
    </section>
    <section className="dashboard-summary" aria-labelledby="activity-heading">
      <h2 id="activity-heading">Your activity</h2>
      {!summary && !summaryError && <p role="status">Loading your activity…</p>}
      {summaryError && <p role="status">Activity is unavailable right now. Your account links still work.</p>}
      {summary && <div className="dashboard-grid">
        <Link className="dashboard-tile" to="/listings/mine"><strong>{summary.activeListings}</strong>{' '}<span>Active listings</span></Link>
        <Link className="dashboard-tile" to="/listings/mine"><strong>{summary.archivedListings}</strong>{' '}<span>Archived listings</span></Link>
        <Link className="dashboard-tile" to="/borrowing"><strong>{summary.incomingBorrowing}</strong>{' '}<span>Borrowing requests to review</span></Link>
        <Link className="dashboard-tile" to="/donations"><strong>{summary.incomingDonations}</strong>{' '}<span>Donation requests to review</span></Link>
        <Link className="dashboard-tile" to="/exchanges"><strong>{summary.incomingExchanges}</strong>{' '}<span>Exchange requests to review</span></Link>
        <div className="dashboard-tile"><strong>{summary.outgoingRequests}</strong>{' '}<span>Open requests you sent</span></div>
        <Link className="dashboard-tile" to="/messages"><strong>{summary.unreadMessages}</strong>{' '}<span>Unread messages</span></Link>
        <Link className="dashboard-tile" to={`/members/${profile.userId}`}><strong>{summary.completedHandovers}</strong>{' '}<span>Completed handovers</span></Link>
      </div>}
    </section>
    <div className="dashboard-listings"><Link className="button button-primary" to="/listings/new">List an item <ArrowRight size={17} aria-hidden="true" /></Link><Link className="text-link" to="/listings/mine">Manage my listings</Link><Link className="text-link" to="/borrowing">Borrowing requests</Link><Link className="text-link" to="/donations">Donation requests</Link><Link className="text-link" to="/exchanges">Exchange requests</Link><Link className="text-link" to="/messages">Messages</Link><Link className="text-link" to="/wishlist">My wishlist</Link><Link className="text-link" to="/profile/edit">Edit public profile</Link><Link className="text-link" to="/listings">Browse community items</Link></div>
  </>
}

export function AdminRoute() {
  const { profile } = useAuth()
  if (!profile?.roles.includes('Admin')) {
    return <>
      <h1>Administrator access required</h1>
      <Link className="text-link" to="/dashboard">Back to dashboard</Link>
    </>
  }
  return <AdminPage />
}

function AdminPage() {
  const { accessToken } = useAuth()
  const [snapshot, setSnapshot] = useState<{ token: string; data?: AdminDashboard } | null>(null)
  const current = snapshot?.token === accessToken ? snapshot : null

  useEffect(() => {
    let active = true
    if (accessToken) void getAdminDashboard(accessToken).then(
      data => { if (active) setSnapshot({ token: accessToken, data }) },
      () => { if (active) setSnapshot({ token: accessToken }) },
    )
    return () => { active = false }
  }, [accessToken])

  const data = current?.data
  const statistics = data ? [
    ['Registered accounts', data.registeredAccounts],
    ['Verified active accounts', data.verifiedActiveAccounts],
    ['Available public listings', data.availableListings],
    ['Archived listings', data.archivedListings],
    ['Completed loans', data.completedLoans],
    ['Completed donations', data.completedDonations],
    ['Completed exchanges', data.completedExchanges],
    ['Published reviews', data.publishedReviews],
  ] as const : []

  return <>
    <h1>Administration</h1>
    <Link className="text-link" to="/dashboard">Back to dashboard</Link>
    <section className="dashboard-summary" aria-labelledby="platform-statistics">
      <h2 id="platform-statistics">Platform statistics</h2>
      {!current && <p role="status">Loading platform statistics…</p>}
      {current && !data && <p role="alert">Platform statistics are unavailable. Check your administrator access and try again.</p>}
      {data && <dl className="dashboard-grid">{statistics.map(([label, value]) =>
        <div className="dashboard-tile" key={label}><dt>{label}</dt><dd><strong>{value}</strong></dd></div>
      )}</dl>}
      {data && accessToken && <ModerationPanel token={accessToken} />}
    </section>
  </>
}

export function NotFoundPage() {
  return <SessionStatus title="Page not found"><Link className="text-link" to="/">Back to home</Link></SessionStatus>
}
