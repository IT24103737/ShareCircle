import { ArrowRight, CalendarDays, PackageOpen } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import QRCode from 'qrcode'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { ItemShell, PageNav } from '../items/ItemPages'
import { useNotifications } from '../notifications/session'
import { changeBorrowRequest, getBorrowHandoverQr, getBorrowRequestPhoto, getBorrowRequests, getBorrowReturnQr, recordReturnCondition, redeemBorrowHandoverQr, redeemBorrowReturnQr } from './api'
import type { BorrowAction, BorrowRequest, BorrowRequestGroup, BorrowRequestPage } from './api'
import type { ItemCondition } from '../items/api'
import './borrowing.css'

function pageFrom(value: string | null) {
  const page = Number(value ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

const requestGroups: BorrowRequestGroup[] = ['Ongoing', 'Completed', 'Closed']
type RequestDirection = 'outgoing' | 'incoming'

function pageParameter(group: BorrowRequestGroup, direction: RequestDirection) {
  return `${group.toLowerCase()}${direction === 'outgoing' ? 'Sent' : 'Received'}Page`
}

function belongsToGroup(request: BorrowRequest, group: BorrowRequestGroup) {
  if (group === 'Ongoing') return request.status === 'Pending' || request.status === 'Approved'
  if (group === 'Completed') return request.status === 'Completed'
  return request.status === 'Declined' || request.status === 'Cancelled'
}

export function BorrowingPage() {
  const { accessToken } = useAuth()
  const { revision } = useNotifications()
  const [searchParams] = useSearchParams()
  const query = searchParams.toString()
  const direction: RequestDirection = searchParams.get('view') === 'received' ? 'incoming' : 'outgoing'
  const group = requestGroups.find(item => item.toLowerCase() === searchParams.get('group')?.toLowerCase()) ?? 'Ongoing'
  const [page, setPage] = useState<BorrowRequestPage | null>(null)
  const [loadError, setLoadError] = useState('')
  const [retryCount, setRetryCount] = useState(0)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    if (accessToken) {
      setPage(null)
      setLoadError('')
      void getBorrowRequests(accessToken, direction,
        pageFrom(searchParams.get(pageParameter(group, direction))), group).then(result => {
        if (active) {
          if (!result.items.every(item => belongsToGroup(item, group))) {
            setLoadError('Borrowing requests came from an outdated API. Restart the API and try again.')
            return
          }
          setPage(result)
          setLoadError('')
        }
      }, (cause) => {
        if (active) {
          setPage(null)
          setLoadError(readAuthError(cause, 'Borrowing requests could not be loaded.').messages.join(' '))
        }
      })
    }
    return () => { active = false }
  }, [accessToken, direction, group, query, revision, retryCount, searchParams])

  function retryLoad() {
    setPage(null)
    setLoadError('')
    setRetryCount(count => count + 1)
  }

  async function act(id: string, action: BorrowAction) {
    if (!accessToken) return
    setBusyId(id)
    setError('')
    try {
      await changeBorrowRequest(accessToken, id, action)
      setRetryCount(count => count + 1)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not update the request.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  async function reportCondition(id: string, condition: ItemCondition, note: string, role: 'owner' | 'borrower') {
    if (!accessToken) return
    setBusyId(id)
    setError('')
    try {
      await recordReturnCondition(accessToken, id, condition, note, role)
      setRetryCount(count => count + 1)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not save the condition report.').messages.join(' '))
    } finally { setBusyId(null) }
  }

  function pageHref(nextPage: number) {
    const next = new URLSearchParams(searchParams)
    next.set(pageParameter(group, direction), String(nextPage))
    return `/borrowing?${next}`
  }

  function viewHref(view: 'sent' | 'received') {
    const next = new URLSearchParams(searchParams)
    next.set('view', view)
    return `/borrowing?${next}`
  }

  function groupHref(nextGroup: BorrowRequestGroup) {
    const next = new URLSearchParams(searchParams)
    next.set('group', nextGroup.toLowerCase())
    return `/borrowing?${next}`
  }

  function section() {
    return <section className="borrowing-section" aria-label={`${group} requests`}>
      <h2>{group} requests</h2>
      {!page && <p role="status">Loading requests…</p>}
      {page && (page.items.length ? <div className="borrowing-grid">{page.items.map((item) =>
        <RequestCard key={item.id} request={item} direction={direction} busy={busyId === item.id} act={act} reportCondition={reportCondition} />)}</div>
        : <p className="listing-empty">No {group.toLowerCase()} requests.</p>)}
      {page && <PageNav current={page.page} total={page.totalCount} pageSize={page.pageSize}
        href={pageHref} ariaLabel="Borrowing request pages" />}
    </section>
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Borrowing</p><h1>Borrowing requests</h1><p>Track the items you requested and respond to neighbors who want to borrow yours.</p></div><Link className="button button-outline" to="/listings">Browse listings <ArrowRight size={17} aria-hidden="true" /></Link></div>
    <nav className="borrowing-view-switch" aria-label="Request direction">
      <Link to={viewHref('sent')} aria-current={direction === 'outgoing' ? 'page' : undefined}>Requests I sent</Link>
      <Link to={viewHref('received')} aria-current={direction === 'incoming' ? 'page' : undefined}>Requests I received</Link>
    </nav>
    <nav className="borrowing-group-switch" aria-label="Request status">
      {requestGroups.map(item => <Link key={item} to={groupHref(item)} aria-current={group === item ? 'page' : undefined}>{item}</Link>)}
    </nav>
    {error && <FormMessages errors={[error]} />}
    {loadError ? <div className="borrowing-load-error"><FormMessages errors={[loadError]} />
      <button className="button button-outline" type="button" onClick={retryLoad}>Try loading again</button></div>
      : section()}
  </ItemShell>
}

export function BorrowHandoverScanPage({ kind = 'handover' }: { kind?: 'handover' | 'return' }) {
  const { accessToken } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const values = new URLSearchParams(location.hash.slice(1))
  const id = values.get('id')
  const token = values.get('token')
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)

  async function confirmReceipt() {
    if (!accessToken || !id || !token || busy) return
    setBusy(true)
    setMessage('Confirming receipt…')
    navigate(kind === 'return' ? '/borrowing/return/scan' : '/borrowing/scan', { replace: true })
    try {
      if (kind === 'return') await redeemBorrowReturnQr(accessToken, id, token)
      else await redeemBorrowHandoverQr(accessToken, id, token)
      setMessage(kind === 'return' ? 'Return confirmed. This borrowing is complete.'
        : 'Receipt confirmed. Your borrowing request is now active.')
    } catch {
      setMessage(`This QR code is invalid, expired, or already used. Ask the ${kind === 'return' ? 'borrower' : 'owner'} for a new code.`)
    } finally { setBusy(false) }
  }
  return <ItemShell><div className="items-heading"><div><p className="eyebrow">Borrowing {kind === 'return' ? 'return' : 'handover'}</p><h1>Confirm {kind === 'return' ? 'return' : 'receipt'}</h1></div></div>
    <p role="status">{message || (id && token ? `Check that you have received the item, then confirm ${kind === 'return' ? 'the return' : 'receipt'} below.` : 'This QR link is missing or has already been opened.')}</p>
    <div className="borrow-scan-actions">
      {id && token && !message && <button className="button button-primary" type="button" onClick={() => { void confirmReceipt() }}>Confirm {kind === 'return' ? 'return' : 'receipt'}</button>}
      <Link className="text-link" to="/borrowing">View borrowing requests <ArrowRight size={16} aria-hidden="true" /></Link>
    </div>
  </ItemShell>
}

function RequestCard({ request, direction, busy, act, reportCondition }: {
  request: BorrowRequest
  direction: 'outgoing' | 'incoming'
  busy: boolean
  act: (id: string, action: BorrowAction) => Promise<void>
  reportCondition: (id: string, condition: ItemCondition, note: string, role: 'owner' | 'borrower') => Promise<void>
}) {
  const { accessToken } = useAuth()
  const [qrImage, setQrImage] = useState('')
  const [qrLink, setQrLink] = useState('')
  const [qrError, setQrError] = useState('')
  const [copyNotice, setCopyNotice] = useState('')
  const [qrExpires, setQrExpires] = useState('')
  const [photoUrl, setPhotoUrl] = useState<string | null>(null)

  useEffect(() => {
    if (!accessToken) return
    let active = true
    let objectUrl: string | null = null
    void getBorrowRequestPhoto(accessToken, request.id).then((photo) => {
      if (!active || !photo) return
      objectUrl = URL.createObjectURL(photo)
      setPhotoUrl(objectUrl)
    }, () => { /* Keep the placeholder when the photo cannot be loaded. */ })
    return () => {
      active = false
      if (objectUrl) URL.revokeObjectURL(objectUrl)
    }
  }, [accessToken, request.id])

  function submitCondition(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    void reportCondition(request.id, String(values.get('condition')) as ItemCondition,
      String(values.get('note') ?? '').trim(), direction === 'incoming' ? 'owner' : 'borrower')
  }

  async function showQr(kind: 'handover' | 'return') {
    if (!accessToken) return
    setQrError('')
    try {
      const code = kind === 'return' ? await getBorrowReturnQr(accessToken, request.id)
        : await getBorrowHandoverQr(accessToken, request.id)
      const link = new URL(kind === 'return' ? '/borrowing/return/scan' : '/borrowing/scan', window.location.origin)
      link.hash = new URLSearchParams({ id: request.id, token: code.token }).toString()
      setQrImage(await QRCode.toDataURL(link.toString(), { width: 220, margin: 2 }))
      setQrLink(link.toString())
      setQrExpires(code.expiresAt)
    } catch (cause) { setQrError(readAuthError(cause, 'Could not create a handover code.').messages.join(' ')) }
  }

  return <article className="borrowing-card">
    <div className="borrowing-card-top"><CalendarDays size={21} aria-hidden="true" /><span className="listing-pill">{request.status}</span></div>
    <div className="borrowing-card-summary">
      <div className="borrowing-thumb">{photoUrl ? <img src={photoUrl} alt={`Photo of ${request.listingTitle}`} /> : <PackageOpen size={26} aria-hidden="true" />}</div>
      <div><h3><Link to={`/listings/${request.listingId}`}>{request.listingTitle}</Link></h3>
        <p>{request.startDate} to {request.endDate} (return date)</p></div>
    </div>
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
      {direction === 'incoming' && request.status === 'Approved' && request.transactionStatus === 'Reserved' && request.ownerHandoverConfirmed &&
        <button className="button button-outline" type="button" onClick={() => { void showQr('handover') }}>Show handover QR</button>}
      {direction === 'outgoing' && request.status === 'Approved' && request.transactionStatus === 'Active' &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'return/request') }}>Start return</button>}
      {direction === 'outgoing' && request.status === 'Approved' && request.transactionStatus === 'ReturnPending' &&
        <button className="button button-outline" type="button" onClick={() => { void showQr('return') }}>Show return QR</button>}
      {direction === 'incoming' && request.status === 'Approved' && request.transactionStatus === 'ReturnPending' &&
        <button className="button button-primary" type="button" disabled={busy} onClick={() => { void act(request.id, 'return/confirm') }}>Confirm return</button>}
      {(request.status === 'Pending' || (request.status === 'Approved' && request.transactionStatus === 'Reserved')) && <button className="text-link" type="button" disabled={busy} onClick={() => { void act(request.id, 'cancel') }}>Cancel request</button>}
    </div>
    {request.status === 'Completed' && request.transactionStatus === 'Completed' && !(direction === 'incoming' ? request.returnConditionReported : request.borrowerReturnConditionReported) &&
      <form className="return-condition-form" onSubmit={submitCondition}>
        <h4>Report condition after return</h4>
        <p>Your {direction === 'incoming' ? 'owner' : 'borrower'} reported assessment will appear publicly in the item's history.</p>
        <label>Condition<select name="condition" required defaultValue="Good"><option value="New">New</option><option value="LikeNew">Like new</option><option value="Good">Good</option><option value="Fair">Fair</option><option value="Poor">Poor</option></select></label>
        <label>Note (optional)<textarea name="note" maxLength={500} rows={3} placeholder="Describe any change in condition. Do not include personal details." /></label>
        <button className="button button-outline" type="submit" disabled={busy}>Save condition report</button>
      </form>}
    {(direction === 'incoming' ? request.returnConditionReported : request.borrowerReturnConditionReported) && <p>Your return condition is recorded in the item history.</p>}
    {qrError && <p role="alert">{qrError}</p>}
    {qrImage && <div className="handover-qr"><img src={qrImage} alt="Borrowing QR code" /><p>{direction === 'outgoing' ? 'Owner' : 'Borrower'}: scan this code while signed in. Expires at {new Date(qrExpires).toLocaleTimeString()}.</p><button className="text-link" type="button" onClick={() => { void navigator.clipboard.writeText(qrLink).then(() => setCopyNotice('Link copied.'), () => setCopyNotice('Could not copy the link in this browser.')) }}>Copy scan link for local testing</button>{copyNotice && <p role="status">{copyNotice}</p>}</div>}
  </article>
}
