import { ArrowRight, Repeat2 } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { ItemShell, PageNav } from '../items/ItemPages'
import { useNotifications } from '../notifications/session'
import { changeExchangeRequest, getExchangeRequests } from './api'
import type { ExchangeAction, ExchangeRequest, ExchangeRequestPage } from './api'
import '../borrowing/borrowing.css'

function pageFrom(value: string | null) {
  const page = Number(value ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

export function ExchangesPage() {
  const { accessToken } = useAuth()
  const { revision } = useNotifications()
  const [searchParams] = useSearchParams()
  const outgoingPage = pageFrom(searchParams.get('outgoingPage'))
  const incomingPage = pageFrom(searchParams.get('incomingPage'))
  const [outgoing, setOutgoing] = useState<ExchangeRequestPage | null>(null)
  const [incoming, setIncoming] = useState<ExchangeRequestPage | null>(null)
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
        getExchangeRequests(accessToken, 'outgoing', outgoingPage),
        getExchangeRequests(accessToken, 'incoming', incomingPage),
      ]).then(([sent, received]) => {
        if (active) { setOutgoing(sent); setIncoming(received); setLoadError('') }
      }, (cause) => {
        if (active) setLoadError(readAuthError(cause, 'Exchange requests could not be loaded.').messages.join(' '))
      })
    }
    return () => { active = false }
  }, [accessToken, outgoingPage, incomingPage, revision, retryCount])

  function retryLoad() {
    setRetryCount(count => count + 1)
  }

  async function act(id: string, action: ExchangeAction) {
    if (!accessToken) return
    setBusyId(id)
    setError('')
    try {
      await changeExchangeRequest(accessToken, id, action)
      setRetryCount(count => count + 1)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not update the exchange request.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  function pageHref(direction: 'outgoing' | 'incoming', page: number) {
    const next = new URLSearchParams(searchParams)
    next.set(direction === 'outgoing' ? 'outgoingPage' : 'incomingPage', String(page))
    return `/exchanges?${next}`
  }

  function section(title: string, page: ExchangeRequestPage | null, direction: 'outgoing' | 'incoming') {
    return <section className="borrowing-section" aria-label={title}>
      <h2>{title}</h2>
      {!page && <p role="status">Loading requests…</p>}
      {page && (page.items.length ? <div className="borrowing-grid">{page.items.map((item) =>
        <ExchangeCard key={item.id} request={item} direction={direction} busy={busyId === item.id} act={act} />)}</div>
        : <p className="listing-empty">No {direction === 'outgoing' ? 'sent' : 'received'} exchange requests yet.</p>)}
      {page && <PageNav current={page.page} total={page.totalCount} pageSize={page.pageSize}
        href={(next) => pageHref(direction, next)} ariaLabel={`${title} pages`} />}
    </section>
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Exchanges</p><h1>Exchange requests</h1><p>Swap available items with another member and confirm the handover together.</p></div><Link className="button button-outline" to="/listings?listingType=Exchange">Browse exchanges <ArrowRight size={17} aria-hidden="true" /></Link></div>
    {error && <FormMessages errors={[error]} />}
    {loadError ? <div className="borrowing-load-error"><FormMessages errors={[loadError]} />
      <button className="button button-outline" type="button" onClick={retryLoad}>Try loading again</button></div>
      : <>{section('Requests I sent', outgoing, 'outgoing')}{section('Requests I received', incoming, 'incoming')}</>}
  </ItemShell>
}

function ExchangeCard({ request, direction, busy, act }: {
  request: ExchangeRequest
  direction: 'outgoing' | 'incoming'
  busy: boolean
  act: (id: string, action: ExchangeAction) => Promise<void>
}) {
  const canCancel = request.status === 'Pending' ||
    (request.status === 'Approved' && !request.requesterConfirmed && !request.ownerConfirmed)
  const confirmed = direction === 'outgoing' ? request.requesterConfirmed : request.ownerConfirmed
  return <article className="borrowing-card">
    <div className="borrowing-card-top"><Repeat2 size={21} aria-hidden="true" /><span className="listing-pill">{request.status}</span></div>
    <h3>{request.status === 'Completed' ? request.requestedListingTitle
      : <Link to={`/listings/${request.requestedListingId}`}>{request.requestedListingTitle}</Link>}
      {' ↔ '}{request.status === 'Completed' ? request.offeredListingTitle
        : <Link to={`/listings/${request.offeredListingId}`}>{request.offeredListingTitle}</Link>}</h3>
    {request.status === 'Approved' && <p>{request.requesterConfirmed && request.ownerConfirmed
      ? 'Both members confirmed' : confirmed ? 'You confirmed; waiting for the other member' : 'Confirm after the physical swap'}</p>}
    <Link className="text-link" to={`/members/${direction === 'outgoing' ? request.requestedOwnerId : request.requesterId}`}>
      {direction === 'outgoing' ? 'View owner' : 'View requester'} <ArrowRight size={14} aria-hidden="true" />
    </Link>
    <div className="borrowing-actions">
      {direction === 'incoming' && request.status === 'Pending' && <>
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'approve') }}>Approve exchange</button>
        <button className="button button-outline" type="button" disabled={busy} onClick={() => { void act(request.id, 'decline') }}>Decline</button>
      </>}
      {request.status === 'Approved' && !confirmed &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'confirm') }}>Confirm swap</button>}
      {canCancel && <button className="text-link" type="button" disabled={busy} onClick={() => { void act(request.id, 'cancel') }}>Cancel request</button>}
    </div>
  </article>
}
