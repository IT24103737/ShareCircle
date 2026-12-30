import { ArrowLeft, ArrowRight, ChevronDown, CircleUserRound, Heart, MapPin, Menu, PackageOpen, Plus, X } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Link, NavLink, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { Brand, FormMessages } from '../components/AuthLayout'
import {
  archiveListing, createListing, getCategories, getListing, getListingHistory, getListings, getMyListings, getWishlist,
  isWishlisted, listingPhotoUrl, removeFromWishlist, removeListingPhoto, restoreListing, saveToWishlist, updateListing, uploadListingPhoto,
} from './api'
import type { Category, ItemCondition, Listing, ListingHistory, ListingInput, ListingPage, ListingType } from './api'
import { prepareListingPhoto } from './photo'
import { createBorrowRequest } from '../borrowing/api'
import { createDonationRequest } from '../donations/api'
import { createExchangeRequest, getMyExchangeOffers } from '../exchanges/api'
import { useNotifications } from '../notifications/session'
import { startMessageThread } from '../messages/api'
import './items.css'

const listingTypes: ListingType[] = ['Borrow', 'Donate', 'Exchange']
const conditions: ItemCondition[] = ['New', 'LikeNew', 'Good', 'Fair', 'Poor']

function label(value: string) {
  return value === 'LikeNew' ? 'Like new' : value
}

export function ItemHeader() {
  const { status } = useAuth()
  const { borrowingUnread, donationsUnread, exchangesUnread, messagesUnread } = useNotifications()
  const [menuOpen, setMenuOpen] = useState(false)
  const mobileMenuRef = useRef<HTMLElement>(null)
  const mobileMenuToggleRef = useRef<HTMLButtonElement>(null)
  const [profileOpen, setProfileOpen] = useState(false)
  const profileMenuRef = useRef<HTMLDivElement>(null)
  const { pathname } = useLocation()
  const profileSection = ['/dashboard', '/profile', '/donations', '/messages', '/wishlist'].some(path => pathname === path || pathname.startsWith(`${path}/`))
  useEffect(() => {
    if (!profileOpen) return
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') setProfileOpen(false) }
    const closeOutside = (event: PointerEvent) => {
      if (event.target instanceof Node && !profileMenuRef.current?.contains(event.target)) setProfileOpen(false)
    }
    document.addEventListener('keydown', close)
    document.addEventListener('pointerdown', closeOutside)
    return () => { document.removeEventListener('keydown', close); document.removeEventListener('pointerdown', closeOutside) }
  }, [profileOpen])
  useEffect(() => {
    if (!menuOpen) return
    const close = (event: KeyboardEvent) => { if (event.key === 'Escape') setMenuOpen(false) }
    const closeOutside = (event: PointerEvent) => {
      if (event.target instanceof Node && !mobileMenuRef.current?.contains(event.target) &&
          !mobileMenuToggleRef.current?.contains(event.target)) setMenuOpen(false)
    }
    document.addEventListener('keydown', close)
    document.addEventListener('pointerdown', closeOutside)
    return () => { document.removeEventListener('keydown', close); document.removeEventListener('pointerdown', closeOutside) }
  }, [menuOpen])
  return <header className="site-header">
    <Brand />
    <button className="mobile-menu-toggle" ref={mobileMenuToggleRef} type="button" aria-controls="item-navigation" aria-expanded={menuOpen}
      aria-label={menuOpen ? 'Close menu' : 'Open menu'} onClick={() => setMenuOpen(value => !value)}>
      {menuOpen ? <X size={20} aria-hidden="true" /> : <Menu size={20} aria-hidden="true" />}<span>Menu</span>
    </button>
    <nav id="item-navigation" ref={mobileMenuRef} className={`header-actions item-navigation${menuOpen ? ' is-open' : ''}`}
      aria-label="Main navigation" onClick={event => { if ((event.target as HTMLElement).closest('a')) { setMenuOpen(false); setProfileOpen(false) } }}>
      <NavLink className="header-link" to="/listings" end>Browse</NavLink>
      <NavLink className="header-link" to="/community-requests">Community needs</NavLink>
      {status === 'authenticated' ? <><NavLink className="header-link" to="/listings/mine">My listings</NavLink><NavLink className="header-link notification-link" to="/borrowing">Requests{borrowingUnread > 0 && <span className="notification-dot" aria-label={`${borrowingUnread} unread borrowing updates`} />}</NavLink><NavLink className="header-link notification-link" to="/exchanges">Exchanges{exchangesUnread > 0 && <span className="notification-dot" aria-label={`${exchangesUnread} unread exchange updates`} />}</NavLink><div className="profile-menu" ref={profileMenuRef}><button className={`profile-menu-toggle${profileSection ? ' is-current' : ''}`} type="button" aria-label="Profile menu" aria-controls="profile-menu-panel" aria-expanded={profileOpen} onClick={() => setProfileOpen(value => !value)}><CircleUserRound size={21} aria-hidden="true" /><span>Profile</span>{donationsUnread + messagesUnread > 0 && <span className="notification-dot" aria-label={`${donationsUnread + messagesUnread} unread profile updates`} />}<ChevronDown size={15} aria-hidden="true" /></button>{profileOpen && <div id="profile-menu-panel" className="profile-menu-panel"><NavLink to="/dashboard">Dashboard</NavLink><NavLink to="/profile/edit">Edit profile</NavLink><NavLink to="/donations">Donations{donationsUnread > 0 && <span className="notification-dot" aria-label={`${donationsUnread} unread donation updates`} />}</NavLink><NavLink to="/messages">Messages{messagesUnread > 0 && <span className="notification-dot" aria-label={`${messagesUnread} unread messages`} />}</NavLink><NavLink to="/wishlist">Wishlist</NavLink></div>}</div></> : <NavLink className="header-link" to="/login">Log in</NavLink>}
      <NavLink className="header-link" to="/about">About us</NavLink>
      <NavLink className="header-link" to="/contact">Contact us</NavLink>
    </nav>
  </header>
}

export function ItemShell({ children }: { children: ReactNode }) {
  return <div className="page"><ItemHeader /><main className="items-layout">{children}</main></div>
}

export function ListingCard({ listing, owner = false }: { listing: Listing; owner?: boolean }) {
  const availability = listing.isOnLoan ? 'On loan' : listing.status
  return <article className="listing-card">
    <div className="listing-card-mark" aria-hidden="true">{listing.hasPhoto ? <img src={listingPhotoUrl(listing)} alt="" loading="lazy" /> : <PackageOpen size={31} />}</div>
    <div className="listing-card-body">
      <div className="listing-meta"><span className="listing-pill">{listing.listingType}</span>{!owner && listing.isOnLoan && <span className="listing-loan-pill">On loan</span>}<span>{listing.categoryName}</span></div>
      <h2>{listing.status === 'Archived' || listing.isModerated ? listing.title : <Link to={`/listings/${listing.id}`}>{listing.title}</Link>}</h2>
      {owner && listing.isModerated && <p>Hidden by moderation. Contact an administrator for review.</p>}
      <p className="listing-excerpt">{listing.description}</p>
      <div className="listing-card-foot"><span><MapPin size={15} aria-hidden="true" /> {listing.city}</span><span>{label(listing.condition)}</span></div>
      {!owner && <Link className="text-link listing-member-link" to={`/members/${listing.ownerId}`}>View member profile <ArrowRight size={14} aria-hidden="true" /></Link>}
      {owner && <div className="listing-owner-actions"><span>{availability}</span>{listing.status !== 'Archived' && <Link className="text-link" to={`/listings/${listing.id}/edit`}>Edit listing <ArrowRight size={15} aria-hidden="true" /></Link>}</div>}
    </div>
  </article>
}

export function PageNav({ current, total, pageSize, href, ariaLabel = 'Listing pages' }: { current: number; total: number; pageSize: number; href: (page: number) => string; ariaLabel?: string }) {
  const pages = Math.ceil(total / pageSize)
  if (pages <= 1) return null
  return <nav aria-label={ariaLabel} className="listing-pages">
    {current > 1 && <Link className="button button-outline" to={href(current - 1)}>Previous</Link>}
    <span>Page {current} of {pages}</span>
    {current < pages && <Link className="button button-outline" to={href(current + 1)}>Next</Link>}
  </nav>
}

function pageFrom(search: URLSearchParams) {
  const page = Number(search.get('page') ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

export function DiscoveryPage() {
  const [searchParams] = useSearchParams()
  const navigate = useNavigate()
  const query = searchParams.toString()
  const [categories, setCategories] = useState<Category[]>([])
  const [result, setResult] = useState<ListingPage | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    void getCategories().then((items) => { if (active) setCategories(items) }, () => { if (active) setError('Categories could not be loaded.') })
    return () => { active = false }
  }, [])

  useEffect(() => {
    let active = true
    void getListings(new URLSearchParams(query)).then(
      (page) => { if (active) { setResult(page); setError('') } },
      () => { if (active) { setResult(null); setError('Listings could not be loaded. Please try again.') } },
    )
    return () => { active = false }
  }, [query])

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    const next = new URLSearchParams()
    for (const key of ['search', 'categoryId', 'listingType', 'city', 'isAvailable']) {
      const value = String(values.get(key) ?? '').trim()
      if (value) next.set(key, value)
    }
    navigate(`/listings${next.size ? `?${next}` : ''}`)
  }

  function pageHref(page: number) {
    const next = new URLSearchParams(query)
    next.set('page', String(page))
    return `/listings?${next}`
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Explore the community</p><h1>Find something to share.</h1><p>Browse items to borrow, receive, or exchange. Sign in when you’re ready to list an item.</p></div><Link className="button button-primary" to="/listings/new"><Plus size={18} aria-hidden="true" /> List an item</Link></div>
    <form className="listing-filters" onSubmit={submit} key={query} aria-label="Filter listings">
      <div className="field"><label htmlFor="item-search">Search</label><input id="item-search" name="search" defaultValue={searchParams.get('search') ?? ''} maxLength={100} placeholder="What are you looking for?" /></div>
      <div className="field"><label htmlFor="item-category">Category</label><select id="item-category" name="categoryId" key={`${query}-${categories.length}`} defaultValue={searchParams.get('categoryId') ?? ''}><option value="">All categories</option>{categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></div>
      <div className="field"><label htmlFor="item-type">Listing type</label><select id="item-type" name="listingType" defaultValue={searchParams.get('listingType') ?? ''}><option value="">All types</option>{listingTypes.map((type) => <option key={type} value={type}>{type}</option>)}</select></div>
      <div className="field"><label htmlFor="item-city">City</label><input id="item-city" name="city" defaultValue={searchParams.get('city') ?? ''} maxLength={100} placeholder="Any city" /></div>
      <div className="field"><label htmlFor="item-availability">Availability</label><select id="item-availability" name="isAvailable" defaultValue={searchParams.get('isAvailable') ?? ''}><option value="">Any</option><option value="true">Available</option><option value="false">Unavailable</option></select></div>
      <button className="button button-primary" type="submit">Apply filters</button>
    </form>
    {error && <FormMessages errors={[error]} />}
    {!error && !result && <p role="status">Loading listings…</p>}
    {result && <>
      <p className="listing-count">{result.totalCount} {result.totalCount === 1 ? 'listing' : 'listings'} found</p>
      {result.items.length ? <div className="listing-grid">{result.items.map((item) => <ListingCard key={item.id} listing={item} />)}</div> : <div className="listing-empty"><PackageOpen size={38} aria-hidden="true" /><h2>No listings found</h2><p>Try a different search or clear the filters.</p><Link className="text-link" to="/listings">Clear filters</Link></div>}
      <PageNav current={result.page} total={result.totalCount} pageSize={result.pageSize} href={pageHref} />
    </>}
  </ItemShell>
}

export function ListingDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { accessToken, profile, status } = useAuth()
  const [listing, setListing] = useState<Listing | null>(null)
  const [history, setHistory] = useState<ListingHistory | null>(null)
  const [historyError, setHistoryError] = useState(false)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState<boolean | null>(null)
  const [saving, setSaving] = useState(false)
  const [messageBusy, setMessageBusy] = useState(false)
  const [requestBusy, setRequestBusy] = useState(false)
  const [requestNotice, setRequestNotice] = useState('')
  const [exchangeOffers, setExchangeOffers] = useState<Listing[]>([])
  const [offersLoading, setOffersLoading] = useState(true)

  useEffect(() => {
    let active = true
    if (id) void getListing(id).then(
      (item) => { if (active) setListing(item) },
      () => { if (active) setError('This listing is unavailable.') },
    )
    return () => { active = false }
  }, [id])

  useEffect(() => {
    let active = true
    if (id) void getListingHistory(id).then(
      (value) => { if (active) setHistory(value) },
      () => { if (active) setHistoryError(true) },
    )
    return () => { active = false }
  }, [id])

  useEffect(() => {
    let active = true
    if (id && accessToken && listing?.ownerId !== profile?.userId) {
      void isWishlisted(accessToken, id).then(
        (value) => { if (active) setSaved(value) },
        () => { if (active) setSaved(null) },
      )
    }
    return () => { active = false }
  }, [accessToken, id, listing?.ownerId, profile?.userId])

  useEffect(() => {
    let active = true
    if (accessToken && listing?.listingType === 'Exchange' && listing.ownerId !== profile?.userId) {
      void getMyExchangeOffers(accessToken).then(
        (offers) => { if (active) { setExchangeOffers(offers); setOffersLoading(false) } },
        (cause) => { if (active) { setError(readAuthError(cause, 'Your exchange items could not be loaded.').messages.join(' ')); setOffersLoading(false) } },
      )
    }
    return () => { active = false }
  }, [accessToken, listing?.listingType, listing?.ownerId, profile?.userId])

  async function toggleWishlist() {
    if (!accessToken || !id || saved === null) return
    setSaving(true)
    setError('')
    try {
      if (saved) await removeFromWishlist(accessToken, id)
      else await saveToWishlist(accessToken, id)
      setSaved(!saved)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not update your wishlist.').messages.join(' '))
    } finally {
      setSaving(false)
    }
  }

  async function requestBorrow(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken || !listing) return
    const values = new FormData(event.currentTarget)
    setRequestBusy(true)
    setError('')
    try {
      await createBorrowRequest(accessToken, {
        listingId: listing.id,
        startDate: String(values.get('startDate') ?? ''),
        endDate: String(values.get('endDate') ?? ''),
      })
      setRequestNotice('Borrowing request sent. The owner can now review it.')
    } catch (cause) {
      setError(readAuthError(cause, 'Could not send the borrowing request.').messages.join(' '))
    } finally {
      setRequestBusy(false)
    }
  }

  async function requestDonation() {
    if (!accessToken || !listing) return
    setRequestBusy(true)
    setError('')
    try {
      await createDonationRequest(accessToken, listing.id)
      setRequestNotice('Donation request sent. The owner can now review it.')
    } catch (cause) {
      setError(readAuthError(cause, 'Could not send the donation request.').messages.join(' '))
    } finally {
      setRequestBusy(false)
    }
  }

  async function requestExchange(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken || !listing) return
    const offeredListingId = String(new FormData(event.currentTarget).get('offeredListingId') ?? '')
    setRequestBusy(true)
    setError('')
    try {
      await createExchangeRequest(accessToken, listing.id, offeredListingId)
      setRequestNotice('Exchange request sent. The owner can now review your offer.')
    } catch (cause) {
      setError(readAuthError(cause, 'Could not send the exchange request.').messages.join(' '))
    } finally {
      setRequestBusy(false)
    }
  }

  async function messageOwner() {
    if (!accessToken || !listing) return
    setMessageBusy(true)
    setError('')
    try {
      const thread = await startMessageThread(accessToken, listing.id)
      navigate(`/messages/${thread.id}`)
    } catch (cause) {
      setError(readAuthError(cause, 'Could not open a conversation with the owner.').messages.join(' '))
    } finally {
      setMessageBusy(false)
    }
  }

  return <ItemShell>
    <Link className="text-link" to="/listings"><ArrowLeft size={16} aria-hidden="true" /> Back to listings</Link>
    {error && <FormMessages errors={[error]} />}
    {requestNotice && <FormMessages notice={requestNotice} />}
    {!error && !listing && <p role="status">Loading listing…</p>}
    {listing && <article className="listing-detail">
      <div className="listing-detail-mark" aria-hidden="true">{listing.hasPhoto ? <img src={listingPhotoUrl(listing)} alt="" /> : <PackageOpen size={60} />}</div>
      <div><div className="listing-meta"><span className="listing-pill">{listing.listingType}</span><span>{listing.categoryName}</span></div><h1>{listing.title}</h1><p className="listing-lead">{listing.description}</p><dl className="listing-facts"><div><dt>Condition</dt><dd>{label(listing.condition)}</dd></div><div><dt>Availability</dt><dd>{listing.isOnLoan ? 'On loan' : listing.status}</dd></div><div><dt>City</dt><dd>{listing.city}</dd></div><div><dt>Member</dt><dd><Link className="text-link" to={`/members/${listing.ownerId}`}>View public profile</Link></dd></div></dl>
        {listing.isOnLoan && <p className="listing-availability-note">This item is with a borrower now. Borrowing requests open again after the owner confirms its return.</p>}
        {profile?.userId === listing.ownerId ? <Link className="button button-primary" to={`/listings/${listing.id}/edit`}>Edit your listing</Link> : status === 'authenticated' ? <button className="button button-outline" type="button" onClick={() => { void toggleWishlist() }} disabled={saving || saved === null}><Heart size={17} fill={saved ? 'currentColor' : 'none'} aria-hidden="true" /> {saved ? 'Remove from wishlist' : 'Save to wishlist'}</button> : <Link className="button button-outline" to="/login" state={{ from: `/listings/${listing.id}` }}>Log in to {listing.listingType === 'Borrow' ? 'borrow or save' : listing.listingType === 'Donate' ? 'request or save' : 'exchange or save'}</Link>}
        {status === 'authenticated' && profile?.userId !== listing.ownerId && <button className="button button-outline message-owner-button" type="button" disabled={messageBusy} onClick={() => { void messageOwner() }}>{messageBusy ? 'Opening…' : 'Message owner'}</button>}
        {status === 'authenticated' && profile?.userId !== listing.ownerId && listing.listingType === 'Borrow' && listing.status === 'Available' && !listing.isOnLoan && <form className="borrow-form" onSubmit={requestBorrow}>
          <h2>Request to borrow</h2><p>Choose a pickup date and a return date. The owner will review your request.</p>
          <div className="listing-form-row"><div className="field"><label htmlFor="borrow-start">Pickup date</label><input id="borrow-start" name="startDate" type="date" min={new Date().toISOString().slice(0, 10)} required /></div><div className="field"><label htmlFor="borrow-end">Return date</label><input id="borrow-end" name="endDate" type="date" min={new Date().toISOString().slice(0, 10)} required /></div></div>
          <button className="button button-primary" type="submit" disabled={requestBusy || Boolean(requestNotice)}>{requestBusy ? 'Sending…' : requestNotice ? 'Request sent' : 'Send borrowing request'}</button>
          {requestNotice && <Link className="text-link" to="/borrowing">View my requests <ArrowRight size={15} aria-hidden="true" /></Link>}
        </form>}
        {status === 'authenticated' && profile?.userId !== listing.ownerId && listing.listingType === 'Donate' && listing.status === 'Available' &&
          <div className="borrow-form"><h2>Request this donation</h2><p>The owner will choose a recipient and confirm handover with them.</p>
            <button className="button button-primary" type="button" disabled={requestBusy || Boolean(requestNotice)} onClick={() => { void requestDonation() }}>{requestBusy ? 'Sending…' : requestNotice ? 'Request sent' : 'Request donation'}</button>
            {requestNotice && <Link className="text-link" to="/donations">View my donation requests <ArrowRight size={15} aria-hidden="true" /></Link>}
          </div>}
        {status === 'authenticated' && profile?.userId !== listing.ownerId && listing.listingType === 'Exchange' && listing.status === 'Available' &&
          <form className="borrow-form" onSubmit={requestExchange}><h2>Propose an exchange</h2><p>Offer one of your available exchange listings. The owner will review both items.</p>
            {offersLoading ? <p role="status">Loading your exchange items…</p> : exchangeOffers.length ? <>
              <div className="field"><label htmlFor="offered-listing">Your item to offer</label><select id="offered-listing" name="offeredListingId" required defaultValue=""><option value="" disabled>Select an item</option>{exchangeOffers.map(item => <option key={item.id} value={item.id}>{item.title}</option>)}</select></div>
              <button className="button button-primary" type="submit" disabled={requestBusy || Boolean(requestNotice)}>{requestBusy ? 'Sending…' : requestNotice ? 'Request sent' : 'Send exchange request'}</button>
            </> : <p><Link className="text-link" to="/listings/new">List an item for exchange first</Link></p>}
            {requestNotice && <Link className="text-link" to="/exchanges">View my exchange requests <ArrowRight size={15} aria-hidden="true" /></Link>}
          </form>}
      </div>
    </article>}
    {listing && <section className="listing-history" aria-labelledby="listing-history-heading">
      <h2 id="listing-history-heading">Item history</h2>
      <p>Current listed condition: {label(history?.currentCondition ?? listing.condition)}. This history records confirmed borrowing handovers and returns; it does not verify changes in condition.</p>
      {historyError && <p>Item history could not be loaded.</p>}
      {!historyError && !history && <p role="status">Loading item history…</p>}
      {history && <ol>{history.events.map((event, index) => <li key={`${event.type}-${event.occurredAt}-${index}`}><strong>{event.type}</strong> <time dateTime={event.occurredAt}>{new Date(event.occurredAt).toLocaleDateString()}</time>{event.condition && <span> · {label(event.condition)}</span>}{event.note && <p>{event.note}</p>}</li>)}</ol>}
    </section>}
  </ItemShell>
}

export function WishlistPage() {
  const { accessToken } = useAuth()
  const [searchParams] = useSearchParams()
  const page = pageFrom(searchParams)
  const [result, setResult] = useState<ListingPage | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    if (accessToken) void getWishlist(accessToken, page).then(
      (items) => { if (active) { setResult(items); setError('') } },
      (cause) => { if (active) { setResult(null); setError(readAuthError(cause, 'Your wishlist could not be loaded.').messages.join(' ')) } },
    )
    return () => { active = false }
  }, [accessToken, page])

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Keep track of discoveries</p><h1>My wishlist</h1><p>Items you save while browsing appear here.</p></div><Link className="button button-outline" to="/listings">Browse listings</Link></div>
    {error && <FormMessages errors={[error]} />}
    {!error && !result && <p role="status">Loading your wishlist…</p>}
    {result && (result.items.length ? <div className="listing-grid">{result.items.map((item) => <ListingCard key={item.id} listing={item} />)}</div> : <div className="listing-empty"><Heart size={38} aria-hidden="true" /><h2>Nothing saved yet</h2><p>Browse listings and tap Save to wishlist on an item you like.</p></div>)}
    {result && <PageNav current={result.page} total={result.totalCount} pageSize={result.pageSize} href={(next) => `/wishlist?page=${next}`} />}
  </ItemShell>
}

export function MyListingsPage() {
  const { accessToken } = useAuth()
  const [searchParams] = useSearchParams()
  const page = pageFrom(searchParams)
  const [result, setResult] = useState<ListingPage | null>(null)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)

  useEffect(() => {
    let active = true
    if (accessToken) void getMyListings(accessToken, page).then(
      (items) => { if (active) { setResult(items); setError('') } },
      (cause) => { if (active) { setResult(null); setError(readAuthError(cause, 'Your listings could not be loaded.').messages.join(' ')) } },
    )
    return () => { active = false }
  }, [accessToken, page])

  async function archive(item: Listing) {
    if (!accessToken || !window.confirm(`Archive “${item.title}”? It will disappear from public browsing.`)) return
    setBusyId(item.id)
    setError('')
    try {
      await archiveListing(accessToken, item.id)
      setResult(await getMyListings(accessToken, page))
    } catch (cause) {
      setError(readAuthError(cause, 'Could not archive this listing.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  async function restore(item: Listing) {
    if (!accessToken || !window.confirm(`Relist “${item.title}”? It will be visible to everyone again.`)) return
    setBusyId(item.id)
    setError('')
    try {
      await restoreListing(accessToken, item.id)
      setResult(await getMyListings(accessToken, page))
    } catch (cause) {
      setError(readAuthError(cause, 'Could not relist this item.').messages.join(' '))
    } finally {
      setBusyId(null)
    }
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Your contributions</p><h1>My listings</h1><p>Manage the things you’re sharing with your community.</p></div><Link className="button button-primary" to="/listings/new"><Plus size={18} aria-hidden="true" /> List an item</Link></div>
    {error && <FormMessages errors={[error]} />}
    {!error && !result && <p role="status">Loading your listings…</p>}
    {result && (result.items.length ? <div className="listing-grid my-listing-grid">{result.items.map((item) => <div className="owner-listing-entry" key={item.id}><ListingCard listing={item} owner />{item.status === 'Archived'
      ? item.canRestore === false ? <p className="listing-restoration-note">Transferred item · cannot relist</p>
        : <button className="archive-button" disabled={busyId === item.id} onClick={() => { void restore(item) }} type="button">{busyId === item.id ? 'Relisting…' : `Relist ${item.title}`}</button>
      : <button className="archive-button" disabled={busyId === item.id} onClick={() => { void archive(item) }} type="button">{busyId === item.id ? 'Archiving…' : `Archive ${item.title}`}</button>}</div>)}</div> : <div className="listing-empty"><PackageOpen size={38} aria-hidden="true" /><h2>No listings yet</h2><p>Your listings will appear here after you create one.</p></div>)}
    {result && <PageNav current={result.page} total={result.totalCount} pageSize={result.pageSize} href={(next) => `/listings/mine?page=${next}`} />}
  </ItemShell>
}

export function ListingEditorPage({ mode }: { mode: 'create' | 'edit' }) {
  const { id } = useParams()
  const [searchParams] = useSearchParams()
  const offerRequestId = mode === 'create' ? searchParams.get('offerRequestId') : null
  const needTitle = searchParams.get('needTitle') ?? ''
  const { accessToken, profile } = useAuth()
  const navigate = useNavigate()
  const [categories, setCategories] = useState<Category[]>([])
  const [listing, setListing] = useState<Listing | null>(null)
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [photoBusy, setPhotoBusy] = useState(false)
  const [photoNotice, setPhotoNotice] = useState('')

  useEffect(() => {
    let active = true
    const tasks: [Promise<Category[]>, Promise<Listing | null>] = [getCategories(), mode === 'edit' && id ? getListing(id) : Promise.resolve(null)]
    void Promise.all(tasks).then(([items, current]) => {
      if (!active) return
      setCategories(items)
      setListing(current)
      if (mode === 'edit' && (!current || current.ownerId !== profile?.userId)) setError('You cannot edit this listing.')
      setLoading(false)
    }, (cause) => {
      if (active) { setError(readAuthError(cause, 'The listing form could not be loaded.').messages.join(' ')); setLoading(false) }
    })
    return () => { active = false }
  }, [id, mode, profile?.userId])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken) return
    const values = new FormData(event.currentTarget)
    const input: ListingInput = {
      categoryId: String(values.get('categoryId') ?? ''),
      title: String(values.get('title') ?? '').trim(),
      description: String(values.get('description') ?? '').trim(),
      condition: String(values.get('condition')) as ItemCondition,
      listingType: String(values.get('listingType')) as ListingType,
      city: String(values.get('city') ?? '').trim(),
      isAvailable: values.get('isAvailable') === 'true',
    }
    setBusy(true)
    setError('')
    try {
      const saved = mode === 'edit' && id ? await updateListing(accessToken, id, input) : await createListing(accessToken, input)
      if (offerRequestId) {
        const next = new URLSearchParams({ offerRequestId, listingId: saved.id, search: needTitle })
        navigate(`/community-requests?${next}`)
      } else navigate(`/listings/${saved.id}`)
    } catch (cause) {
      setError(readAuthError(cause, 'The listing could not be saved.').messages.join(' '))
    } finally {
      setBusy(false)
    }
  }

  async function uploadPhoto(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken || !id) return
    const file = (event.currentTarget.elements.namedItem('photo') as HTMLInputElement | null)?.files?.[0]
    if (!file || file.size === 0) {
      setError('Choose a photo before uploading.')
      return
    }
    setPhotoBusy(true)
    setError('')
    setPhotoNotice('')
    try {
      await uploadListingPhoto(accessToken, id, await prepareListingPhoto(file))
      setListing(await getListing(id))
      setPhotoNotice('Photo saved. It is now visible on your public listing.')
    } catch (cause) {
      setError(cause instanceof Error && !(cause as { response?: unknown }).response
        ? cause.message : readAuthError(cause, 'The photo could not be saved.').messages.join(' '))
    } finally {
      setPhotoBusy(false)
    }
  }

  async function removePhoto() {
    if (!accessToken || !id) return
    setPhotoBusy(true)
    setError('')
    setPhotoNotice('')
    try {
      await removeListingPhoto(accessToken, id)
      setListing(await getListing(id))
      setPhotoNotice('Photo removed.')
    } catch (cause) {
      setError(readAuthError(cause, 'The photo could not be removed.').messages.join(' '))
    } finally {
      setPhotoBusy(false)
    }
  }

  return <ItemShell>
    <Link className="text-link" to="/listings/mine"><ArrowLeft size={16} aria-hidden="true" /> My listings</Link>
    <div className="items-heading"><div><p className="eyebrow">Share with your community</p><h1>{mode === 'edit' ? 'Edit listing' : 'List an item'}</h1><p>{offerRequestId ? 'List the item you can offer. We’ll take you back to the community request afterward.' : 'Add clear details so neighbors know what you’re offering.'}</p></div></div>
    {error && <FormMessages errors={[error]} />}
    {photoNotice && <FormMessages notice={photoNotice} />}
    {loading && <p role="status">Loading listing form…</p>}
    {!loading && !(mode === 'edit' && (!listing || listing.ownerId !== profile?.userId)) && <form className="listing-editor" onSubmit={submit} key={listing?.id ?? 'new'}>
      <div className="field"><label htmlFor="listing-title">Title</label><input id="listing-title" name="title" required maxLength={120} defaultValue={listing?.title ?? ''} placeholder="e.g. Cordless drill" /></div>
      <div className="field"><label htmlFor="listing-description">Description</label><textarea id="listing-description" name="description" required maxLength={2000} rows={5} defaultValue={listing?.description ?? ''} placeholder="Describe the item and any important details." /></div>
      <div className="listing-form-row"><div className="field"><label htmlFor="listing-category">Category</label><select id="listing-category" name="categoryId" required defaultValue={listing?.categoryId ?? ''}><option value="" disabled>Select a category</option>{categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></div><div className="field"><label htmlFor="listing-type">Listing type</label><select id="listing-type" name="listingType" required defaultValue={listing?.listingType ?? 'Borrow'}>{listingTypes.map((type) => <option key={type} value={type}>{type}</option>)}</select></div></div>
      <div className="listing-form-row"><div className="field"><label htmlFor="listing-condition">Condition</label><select id="listing-condition" name="condition" required defaultValue={listing?.condition ?? 'Good'}>{conditions.map((condition) => <option key={condition} value={condition}>{label(condition)}</option>)}</select></div><div className="field"><label htmlFor="listing-city">City</label><input id="listing-city" name="city" required maxLength={100} defaultValue={listing?.city ?? ''} placeholder="City only" /></div></div>
      <div className="field"><label htmlFor="listing-available">Availability</label><select id="listing-available" name="isAvailable" defaultValue={listing?.status === 'Unavailable' ? 'false' : 'true'}><option value="true">Available now</option><option value="false">Currently unavailable</option></select><small>Only your city appears publicly. Do not include an address or phone number in your description.</small></div>
      <button className="button button-primary" disabled={busy} type="submit">{busy ? 'Saving…' : mode === 'edit' ? 'Save changes' : 'Create listing'} <ArrowRight size={17} aria-hidden="true" /></button>
    </form>}
    {mode === 'create' && <p className="listing-photo-hint">After creating your listing, use Edit your listing to add a photo.</p>}
    {mode === 'edit' && listing && listing.ownerId === profile?.userId && <section className="listing-photo-editor" aria-labelledby="photo-heading">
      <h2 id="photo-heading">Listing photo</h2>
      {listing.hasPhoto && <img className="listing-photo-preview" src={listingPhotoUrl(listing)} alt={`Photo of ${listing.title}`} />}
      <p>Choose a JPG, PNG, or WebP image. ShareCircle prepares a PNG and removes embedded metadata before saving it.</p>
      <form onSubmit={uploadPhoto} noValidate><div className="field"><label htmlFor="listing-photo">Choose photo</label><input id="listing-photo" name="photo" type="file" accept="image/jpeg,image/png,image/webp" /></div><button className="button button-primary" type="submit" disabled={photoBusy}>{photoBusy ? 'Saving photo…' : listing.hasPhoto ? 'Replace photo' : 'Add photo'}</button></form>
      {listing.hasPhoto && <button className="archive-button" type="button" onClick={() => { void removePhoto() }} disabled={photoBusy}>Remove photo</button>}
    </section>}
  </ItemShell>
}
