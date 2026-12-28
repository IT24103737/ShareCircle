import { ArrowRight, LogOut, UserRound } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, Outlet, useLocation, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { returnPath } from '../auth/navigation'
import { useAuth } from '../auth/session'
import { Brand, FormMessages } from './AuthLayout'
import { getAdminDashboard, getAdminStatistic, getMemberDashboard } from '../dashboard/api'
import type { AdminDashboard, AdminStatisticPage, MemberDashboard } from '../dashboard/api'
import '../dashboard/dashboard.css'
import './home-features.css'
import { ModerationPanel } from '../dashboard/ModerationPanel'
import { ItemHeader } from '../items/ItemPages'

export function HomePage() {
  const { status } = useAuth()
  const authenticated = status === 'authenticated'
  const tourRef = useRef<HTMLElement>(null)

  useEffect(() => {
    const tour = tourRef.current
    if (!tour || typeof IntersectionObserver === 'undefined' || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const home = tour.closest<HTMLElement>('.home-page')
    const hero = home?.querySelector<HTMLElement>('.hero-layout')
    const panels = tour.querySelectorAll<HTMLElement>('.feature-tour-intro, .feature-panel')
    const observer = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        entry.target.classList.toggle('is-visible', entry.isIntersecting)
      })
    }, { threshold: 0.15, rootMargin: '0px 0px -40px 0px' })
    if (hero) observer.observe(hero)
    panels.forEach((panel) => observer.observe(panel))
    home?.classList.add('is-animated')
    tour.classList.add('is-animated')
    return () => { observer.disconnect(); home?.classList.remove('is-animated'); tour.classList.remove('is-animated') }
  }, [])

  const features = [
    { title: 'Community needs', label: 'Find what your neighbors need', description: 'Post an item you are looking for, even when nobody has listed it yet. Neighbors can offer a listed item and start a conversation.', image: '/features/community-needs.webp', alt: 'Neighbors discussing a sewing machine and sewing supplies', link: '/community-requests', action: 'Explore community needs' },
    { title: 'Borrowing requests', label: 'Borrow with a clear plan', description: 'Choose an item, request the dates you need it, and let the owner respond. Follow the handover and return together.', image: '/features/requests.webp', alt: 'Neighbors handing over a cordless drill in its case', link: authenticated ? '/borrowing' : '/listings?listingType=Borrow', action: authenticated ? 'View borrowing requests' : 'Find something to borrow' },
    { title: 'Exchanges', label: 'Trade what you have for what you need', description: 'Offer one of your listed items for another member’s item. Both members review the swap and confirm it after exchanging.', image: '/features/exchanges.webp', alt: 'Neighbors exchanging a projector and cookbooks', link: '/listings?listingType=Exchange', action: 'Browse exchanges' },
    { title: 'Donations', label: 'Give useful things a new home', description: 'List something you no longer need, or request an item a neighbor is giving away. The owner chooses who receives it.', image: '/features/donations.webp', alt: 'A neighbor giving a child’s bicycle to a family', link: '/listings?listingType=Donate', action: 'Browse donations' },
    { title: 'Messages', label: 'Agree on the details privately', description: 'Ask questions, coordinate a meeting, and keep the conversation in ShareCircle before completing a request.', image: '/features/messages.webp', alt: 'Two neighbors messaging about a shared household tool', link: authenticated ? '/messages' : '/register', action: authenticated ? 'Open messages' : 'Join the conversation' },
  ]

  return (
    <div className="page home-page">
      <header className="site-header home-header">
        <Brand />
        <nav aria-label="Account" className="header-actions">
          <Link className="header-link" to="/listings">Browse items</Link>
          <Link className="header-link" to="/about">About us</Link>
          <Link className="header-link" to="/contact">Contact us</Link>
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
          <span className="hero-kicker">A more generous way to live</span>
          <h1><span>Share more.</span><br /><em>Waste less.</em></h1>
          <p className="hero-tagline">Borrow, lend, donate, and exchange everyday things with people near you.</p>
          <div className="hero-actions"><Link className="button button-primary" to={authenticated ? '/dashboard' : '/register'}>
            {authenticated ? 'Open dashboard' : 'Get started'} <ArrowRight size={19} aria-hidden="true" />
          </Link>
          <Link className="button button-outline" to="/listings">Browse listings <ArrowRight size={17} aria-hidden="true" /></Link></div>
        </section>
        <div className="community-photo hero-photo" role="img" aria-label="Neighbors sharing a toolbox over a garden fence" />
      </main>
      <section className="feature-tour" ref={tourRef} aria-labelledby="feature-tour-title">
        <div className="feature-tour-intro"><span className="hero-kicker">Made for sharing nearby</span><h2 id="feature-tour-title">One community. More ways to share.</h2><p>Discover how ShareCircle helps useful things move between neighbors.</p></div>
        <div className="feature-tour-list">{features.map((feature, index) => <article className="feature-panel" key={feature.title}>
          <div className="feature-panel-image"><img src={feature.image} alt={feature.alt} loading="lazy" decoding="async" /></div>
          <div className="feature-panel-copy"><span className="feature-number">{String(index + 1).padStart(2, '0')} / 05</span><p className="feature-label">{feature.title}</p><h3>{feature.label}</h3><p>{feature.description}</p><Link className="feature-link" to={feature.link}>{feature.action} <ArrowRight size={18} aria-hidden="true" /></Link></div>
        </article>)}</div>
      </section>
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

  return <div className="page account-page">
    <ItemHeader />
    <main className="account-layout">
      <div className="account-toolbar">
        <button className="button button-outline" type="button" onClick={logout} disabled={busy}>
          <LogOut size={17} aria-hidden="true" /> {busy ? 'Logging out…' : 'Log out'}
        </button>
      </div>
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
    {summary && <section className="dashboard-summary" aria-labelledby="sustainability-heading">
      <h2 id="sustainability-heading">Your sharing impact</h2>
      <p className="dashboard-impact-note">Completed handovers keep useful items circulating in the community. These counts reflect real activity, not estimated carbon savings.</p>
      <div className="dashboard-grid">
        <Link className="dashboard-tile" to="/borrowing"><strong>{summary.completedBorrowing}</strong>{' '}<span>Completed borrows</span></Link>
        <Link className="dashboard-tile" to="/donations"><strong>{summary.completedDonations}</strong>{' '}<span>Completed donations</span></Link>
        <Link className="dashboard-tile" to="/exchanges"><strong>{summary.completedExchanges}</strong>{' '}<span>Completed exchanges</span></Link>
      </div>
    </section>}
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
  const [searchParams, setSearchParams] = useSearchParams()
  const category = searchParams.get('category')
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const [snapshot, setSnapshot] = useState<{ token: string; data?: AdminDashboard } | null>(null)
  const [detail, setDetail] = useState<{ key: string; data?: AdminStatisticPage } | null>(null)
  const current = snapshot?.token === accessToken ? snapshot : null

  useEffect(() => {
    let active = true
    if (accessToken) void getAdminDashboard(accessToken).then(
      data => { if (active) setSnapshot({ token: accessToken, data }) },
      () => { if (active) setSnapshot({ token: accessToken }) },
    )
    return () => { active = false }
  }, [accessToken])

  useEffect(() => {
    if (!accessToken || !category) return
    let active = true
    const key = `${accessToken}:${category}:${page}`
    void getAdminStatistic(accessToken, category, page).then(
      data => { if (active) setDetail({ key, data }) },
      () => { if (active) setDetail({ key }) },
    )
    return () => { active = false }
  }, [accessToken, category, page])

  const data = current?.data
  const statistics = data ? [
    ['Registered accounts', data.registeredAccounts, 'registered-accounts'],
    ['Verified active accounts', data.verifiedActiveAccounts, 'verified-accounts'],
    ['Available public listings', data.availableListings, 'available-listings'],
    ['Archived listings', data.archivedListings, 'archived-listings'],
    ['Completed loans', data.completedLoans, 'completed-loans'],
    ['Completed donations', data.completedDonations, 'completed-donations'],
    ['Completed exchanges', data.completedExchanges, 'completed-exchanges'],
    ['Published reviews', data.publishedReviews, 'published-reviews'],
  ] as const : []

  return <>
    <h1>Administration</h1>
    <Link className="text-link" to="/dashboard">Back to dashboard</Link>
    <section className="dashboard-summary" aria-labelledby="platform-statistics">
      <h2 id="platform-statistics">Platform statistics</h2>
      {!current && <p role="status">Loading platform statistics…</p>}
      {current && !data && <p role="alert">Platform statistics are unavailable. Check your administrator access and try again.</p>}
      {data && <div className="dashboard-grid">{statistics.map(([label, value, key]) =>
        <Link className="dashboard-tile" key={key} to={`/admin?category=${key}`}><span>{label}</span>{' '}<strong>{value}</strong></Link>
      )}</div>}
      {category && <section className="dashboard-summary admin-statistic-detail" aria-labelledby="statistic-detail">
        <h2 id="statistic-detail">{statistics.find(([, , key]) => key === category)?.[0] ?? 'Statistic details'}</h2>
        {detail?.key !== `${accessToken}:${category}:${page}` && <p role="status">Loading records…</p>}
        {detail?.key === `${accessToken}:${category}:${page}` && !detail.data && <p role="alert">Records could not be loaded.</p>}
        {detail?.key === `${accessToken}:${category}:${page}` && detail.data && <>
          <div className="admin-statistic-list">{detail.data.items.map(item => <article className="account-card" key={item.id}><strong>{item.title}</strong><p>{item.detail}</p></article>)}</div>
          {detail.data.totalCount === 0 && <p>No records in this category.</p>}
          <nav aria-label="Statistic pages"><button className="button button-outline" disabled={page === 1} onClick={() => setSearchParams({ category, page: String(page - 1) })}>Previous</button>
            <span> Page {page} </span><button className="button button-outline" disabled={page * 20 >= detail.data.totalCount} onClick={() => setSearchParams({ category, page: String(page + 1) })}>Next</button></nav>
          <Link className="text-link" to="/admin">Back to moderation</Link>
        </>}
      </section>}
      {!category && data && accessToken && <ModerationPanel token={accessToken} />}
    </section>
  </>
}

export function NotFoundPage() {
  return <SessionStatus title="Page not found"><Link className="text-link" to="/">Back to home</Link></SessionStatus>
}
