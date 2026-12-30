import { ArrowRight, Gift } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { ItemShell, PageNav } from '../items/ItemPages'
import { useNotifications } from '../notifications/session'
import { changeDonationRequest, getDonationRequests } from './api'
import type { DonationAction, DonationRequest, DonationRequestPage } from './api'
import '../borrowing/borrowing.css'

function pageFrom(value: string | null) {
  const page = Number(value ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

export function DonationsPage() {
  const { accessToken } = useAuth()
  const { revision } = useNotifications()
  const [searchParams] = useSearchParams()
  const outgoingPage = pageFrom(searchParams.get('outgoingPage'))
  const incomingPage = pageFrom(searchParams.get('incomingPage'))
  const [outgoing, setOutgoing] = useState<DonationRequestPage | null>(null)
  const [incoming, setIncoming] = useState<DonationRequestPage | null>(null)
  const [loadError, setLoadError] = useState('')
  const [retryCount, setRetryCount] = useState(0)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    if (accessToken) {
      setOutgoing(null)
      setIncoming(null)
      setLoadError('')
      void Promise.all([
        getDonationRequests(accessToken, 'outgoing', outgoingPage),
        getDonationRequests(accessToken, 'incoming', incomingPage),
      ]).then(([sent, received]) => {
        if (active) { setOutgoing(sent); setIncoming(received); setLoadError('') }
      }, (cause) => {
        if (active) setLoadError(readAuthError(cause, 'Donation requests could not be loaded.').messages.join(' '))
      })
    }
    return () => { active = false }
  }, [accessToken, outgoingPage, incomingPage, revision, retryCount])

  function retryLoad() {
    setRetryCount(count => count + 1)
  }

  async function act(id: string, action: DonationAction) {
    if (!accessToken) return
    setBusyId(id)
    setError('')
    try {
      await changeDonationRequest(accessToken, id, action)
      setRetryCount(count => count + 1)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not update the donation request.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  function pageHref(direction: 'outgoing' | 'incoming', page: number) {
    const next = new URLSearchParams(searchParams)
    next.set(direction === 'outgoing' ? 'outgoingPage' : 'incomingPage', String(page))
    return `/donations?${next}`
  }

  function section(title: string, page: DonationRequestPage | null, direction: 'outgoing' | 'incoming') {
    return <section className="borrowing-section" aria-label={title}>
      <h2>{title}</h2>
      {!page && <p role="status">Loading requests…</p>}
      {page && (page.items.length ? <div className="borrowing-grid">{page.items.map((item) =>
        <DonationCard key={item.id} request={item} direction={direction} busy={busyId === item.id} act={act} />)}</div>
        : <p className="listing-empty">No {direction === 'outgoing' ? 'sent' : 'received'} donation requests yet.</p>)}
      {page && <PageNav current={page.page} total={page.totalCount} pageSize={page.pageSize}
        href={(next) => pageHref(direction, next)} ariaLabel={`${title} pages`} />}
    </section>
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Donations</p><h1>Donation requests</h1><p>Offer an item to one neighbor, then confirm handover together.</p></div><Link className="button button-outline" to="/listings?listingType=Donate">Browse donations <ArrowRight size={17} aria-hidden="true" /></Link></div>
    {error && <FormMessages errors={[error]} />}
    {loadError ? <div className="borrowing-load-error"><FormMessages errors={[loadError]} />
      <button className="button button-outline" type="button" onClick={retryLoad}>Try loading again</button></div>
      : <>{section('Requests I sent', outgoing, 'outgoing')}{section('Requests I received', incoming, 'incoming')}</>}
  </ItemShell>
}

function DonationCard({ request, direction, busy, act }: {
  request: DonationRequest
  direction: 'outgoing' | 'incoming'
  busy: boolean
  act: (id: string, action: DonationAction) => Promise<void>
}) {
  return <article className="borrowing-card">
    <div className="borrowing-card-top"><Gift size={21} aria-hidden="true" /><span className="listing-pill">{request.status}</span></div>
    <h3>{request.status === 'Completed' ? request.listingTitle
      : <Link to={`/listings/${request.listingId}`}>{request.listingTitle}</Link>}</h3>
    {request.status === 'Approved' && <p>{request.ownerHandoverConfirmed ? 'Owner confirmed; waiting for recipient' : 'Waiting for owner to confirm handover'}</p>}
    <Link className="text-link" to={`/members/${direction === 'outgoing' ? request.ownerId : request.recipientId}`}>
      {direction === 'outgoing' ? 'View owner' : 'View recipient'} <ArrowRight size={14} aria-hidden="true" />
    </Link>
    <div className="borrowing-actions">
      {direction === 'incoming' && request.status === 'Pending' && <>
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'approve') }}>Approve donation</button>
        <button className="button button-outline" type="button" disabled={busy} onClick={() => { void act(request.id, 'decline') }}>Decline</button>
      </>}
      {direction === 'incoming' && request.status === 'Approved' && !request.ownerHandoverConfirmed &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'handover/confirm-owner') }}>Confirm handover</button>}
      {direction === 'outgoing' && request.status === 'Approved' && request.ownerHandoverConfirmed &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'handover/confirm-receipt') }}>Confirm receipt</button>}
      {(request.status === 'Pending' || request.status === 'Approved') &&
        <button className="text-link" type="button" disabled={busy} onClick={() => { void act(request.id, 'cancel') }}>Cancel request</button>}
    </div>
  </article>
}
