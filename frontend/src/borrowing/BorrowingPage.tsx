import { ArrowRight, CalendarDays } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { ItemShell, PageNav } from '../items/ItemPages'
import { useNotifications } from '../notifications/session'
import { changeBorrowRequest, getBorrowRequests } from './api'
import type { BorrowAction, BorrowRequest, BorrowRequestPage } from './api'
import './borrowing.css'

function pageFrom(value: string | null) {
  const page = Number(value ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

export function BorrowingPage() {
  const { accessToken } = useAuth()
  const { revision } = useNotifications()
  const [searchParams] = useSearchParams()
  const outgoingPage = pageFrom(searchParams.get('outgoingPage'))
  const incomingPage = pageFrom(searchParams.get('incomingPage'))
  const [outgoing, setOutgoing] = useState<BorrowRequestPage | null>(null)
  const [incoming, setIncoming] = useState<BorrowRequestPage | null>(null)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    if (accessToken) {
      void Promise.all([
        getBorrowRequests(accessToken, 'outgoing', outgoingPage),
        getBorrowRequests(accessToken, 'incoming', incomingPage),
      ]).then(([sent, received]) => {
        if (active) { setOutgoing(sent); setIncoming(received); setError('') }
      }, (cause) => {
        if (active) setError(readAuthError(cause, 'Borrowing requests could not be loaded.').messages.join(' '))
      })
    }
    return () => { active = false }
  }, [accessToken, outgoingPage, incomingPage, revision])

  async function act(id: string, action: BorrowAction) {
    if (!accessToken) return
    setBusyId(id)
    setError('')
    try {
      await changeBorrowRequest(accessToken, id, action)
      const [sent, received] = await Promise.all([
        getBorrowRequests(accessToken, 'outgoing', outgoingPage),
        getBorrowRequests(accessToken, 'incoming', incomingPage),
      ])
      setOutgoing(sent)
      setIncoming(received)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not update the request.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  function pageHref(direction: 'outgoing' | 'incoming', page: number) {
    const next = new URLSearchParams(searchParams)
    next.set(direction === 'outgoing' ? 'outgoingPage' : 'incomingPage', String(page))
    return `/borrowing?${next}`
  }

  function section(title: string, page: BorrowRequestPage | null, direction: 'outgoing' | 'incoming') {
    return <section className="borrowing-section" aria-label={title}>
      <h2>{title}</h2>
      {!page && <p role="status">Loading requests…</p>}
      {page && (page.items.length ? <div className="borrowing-grid">{page.items.map((item) =>
        <RequestCard key={item.id} request={item} direction={direction} busy={busyId === item.id} act={act} />)}</div>
        : <p className="listing-empty">No {direction === 'outgoing' ? 'sent' : 'received'} requests yet.</p>)}
      {page && <PageNav current={page.page} total={page.totalCount} pageSize={page.pageSize}
        href={(next) => pageHref(direction, next)} />}
    </section>
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Borrowing</p><h1>Borrowing requests</h1><p>Track the items you requested and respond to neighbors who want to borrow yours.</p></div><Link className="button button-outline" to="/listings">Browse listings <ArrowRight size={17} aria-hidden="true" /></Link></div>
    {error && <FormMessages errors={[error]} />}
    {section('Requests I sent', outgoing, 'outgoing')}
    {section('Requests I received', incoming, 'incoming')}
  </ItemShell>
}

function RequestCard({ request, direction, busy, act }: {
  request: BorrowRequest
  direction: 'outgoing' | 'incoming'
  busy: boolean
  act: (id: string, action: BorrowAction) => Promise<void>
}) {
  return <article className="borrowing-card">
    <div className="borrowing-card-top"><CalendarDays size={21} aria-hidden="true" /><span className="listing-pill">{request.status}</span></div>
    <h3><Link to={`/listings/${request.listingId}`}>{request.listingTitle}</Link></h3>
    <p>{request.startDate} to {request.endDate} (return date)</p>
    {request.transactionStatus && <p>Handover: {request.transactionStatus === 'Reserved'
      ? (request.ownerHandoverConfirmed ? 'Owner confirmed; waiting for borrower' : 'Waiting for owner confirmation')
      : request.transactionStatus === 'Active' ? 'With borrower'
        : request.transactionStatus === 'ReturnPending' ? 'Waiting for owner to confirm return'
          : request.transactionStatus}</p>}
    <Link className="text-link" to={`/members/${direction === 'outgoing' ? request.ownerId : request.borrowerId}`}>
      {direction === 'outgoing' ? 'View owner' : 'View borrower'} <ArrowRight size={14} aria-hidden="true" />
    </Link>
    <div className="borrowing-actions">
      {direction === 'incoming' && request.status === 'Pending' && <>
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'approve') }}>Approve</button>
        <button className="button button-outline" type="button" disabled={busy} onClick={() => { void act(request.id, 'decline') }}>Decline</button>
      </>}
      {direction === 'incoming' && request.status === 'Approved' && request.transactionStatus === 'Reserved' && !request.ownerHandoverConfirmed &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'handover/confirm-owner') }}>Confirm handover</button>}
      {direction === 'outgoing' && request.status === 'Approved' && request.transactionStatus === 'Reserved' && request.ownerHandoverConfirmed &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'handover/confirm-receipt') }}>Confirm receipt</button>}
      {direction === 'outgoing' && request.transactionStatus === 'Active' &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'return/request') }}>Start return</button>}
      {direction === 'incoming' && request.transactionStatus === 'ReturnPending' &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'return/confirm') }}>Confirm return</button>}
      {(request.status === 'Pending' || (request.status === 'Approved' && request.transactionStatus === 'Reserved')) && <button className="text-link" type="button" disabled={busy} onClick={() => { void act(request.id, 'cancel') }}>Cancel request</button>}
    </div>
  </article>
}
