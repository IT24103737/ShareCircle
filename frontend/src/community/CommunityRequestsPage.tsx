import { ArrowRight, MapPin, Plus } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { getCategories, getMyListings } from '../items/api'
import type { Category, Listing } from '../items/api'
import { ItemShell, PageNav } from '../items/ItemPages'
import { createCommunityRequest, getCommunityRequests, getMyCommunityOffers, getMyCommunityRequests, offerCommunityItem, setCommunityRequestClosed, withdrawCommunityOffer } from './api'
import type { CommunityOffer, CommunityRequest, CommunityRequestPage } from './api'
import './community.css'

export function CommunityRequestsPage() {
  const { accessToken, profile, status } = useAuth()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const queryKey = searchParams.toString()
  const returningRequestId = searchParams.get('offerRequestId')
  const returningListingId = searchParams.get('listingId')
  const [categories, setCategories] = useState<Category[]>([])
  const [publicRequests, setPublicRequests] = useState<CommunityRequestPage | null>(null)
  const [mine, setMine] = useState<CommunityRequestPage | null>(null)
  const [offerListings, setOfferListings] = useState<Listing[]>([])
  const [myOffers, setMyOffers] = useState<CommunityOffer[]>([])
  const [offerFor, setOfferFor] = useState<string | null>(returningRequestId)
  const [error, setError] = useState('')
  const [publicLoadError, setPublicLoadError] = useState('')
  const [publicRetry, setPublicRetry] = useState(0)
  const [notice, setNotice] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let active = true
    void getCategories().then(result => { if (active) setCategories(result) }, () => { if (active) setError('Categories could not be loaded.') })
    return () => { active = false }
  }, [])

  useEffect(() => {
    let active = true
    void getCommunityRequests(new URLSearchParams(queryKey)).then(
      result => { if (active) { setPublicRequests(result); setPublicLoadError('') } },
      () => { if (active) setPublicLoadError('Community requests could not be loaded.') },
    )
    return () => { active = false }
  }, [queryKey, publicRetry])

  useEffect(() => {
    let active = true
    if (accessToken) void getMyCommunityRequests(accessToken).then(
      result => { if (active) setMine(result) },
      () => { if (active) setError('Your requests could not be loaded.') },
    )
    return () => { active = false }
  }, [accessToken])

  useEffect(() => {
    let active = true
    if (accessToken) void Promise.all([getMyListings(accessToken, 1, 100), getMyCommunityOffers(accessToken)]).then(
      ([result, offers]) => { if (active) {
        setMyOffers(offers)
        const reserved = new Set(offers.map(offer => offer.listingId))
        setOfferListings(result.items.filter(item => item.status === 'Available' && !item.isModerated && !item.isOnLoan && !reserved.has(item.id)))
      } },
      () => { if (active) setError('Your listings or offers could not be loaded.') },
    )
    return () => { active = false }
  }, [accessToken])

  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const next = new URLSearchParams()
    for (const key of ['search', 'categoryId', 'city']) {
      const value = String(data.get(key) ?? '').trim()
      if (value) next.set(key, value)
    }
    setSearchParams(next)
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken) return
    const form = event.currentTarget
    const data = new FormData(form)
    setBusy(true)
    setError('')
    setNotice('')
    try {
      await createCommunityRequest(accessToken, {
        categoryId: String(data.get('categoryId')),
        title: String(data.get('title')).trim(),
        description: String(data.get('description')).trim(),
        city: String(data.get('city')).trim(),
      })
      form.reset()
      setMine(await getMyCommunityRequests(accessToken))
      setPublicRequests(await getCommunityRequests(new URLSearchParams(queryKey)))
      setNotice('Your community request is now visible on the board.')
    } catch (cause) { setError(readAuthError(cause, 'Could not post your request.').messages.join(' ')) }
    finally { setBusy(false) }
  }

  async function toggle(item: CommunityRequest) {
    if (!accessToken) return
    setBusy(true)
    setError('')
    try {
      await setCommunityRequestClosed(accessToken, item.id, !item.isClosed)
      setMine(await getMyCommunityRequests(accessToken))
      setPublicRequests(await getCommunityRequests(new URLSearchParams(queryKey)))
    } catch (cause) { setError(readAuthError(cause, 'Could not update your request.').messages.join(' ')) }
    finally { setBusy(false) }
  }

  async function offer(event: FormEvent<HTMLFormElement>, requestId: string) {
    event.preventDefault()
    if (!accessToken) return
    const data = new FormData(event.currentTarget)
    setBusy(true)
    setError('')
    try {
      const result = await offerCommunityItem(accessToken, requestId,
        String(data.get('listingId')), String(data.get('message')).trim())
      navigate(`/messages/${result.threadId}`)
    } catch (cause) { setError(readAuthError(cause, 'Could not send your offer.').messages.join(' ')) }
    finally { setBusy(false) }
  }

  async function withdraw(offer: CommunityOffer) {
    if (!accessToken) return
    setBusy(true)
    setError('')
    try {
      await withdrawCommunityOffer(accessToken, offer.id)
      setMyOffers(await getMyCommunityOffers(accessToken))
      const listings = await getMyListings(accessToken, 1, 100)
      setOfferListings(listings.items.filter(item => item.status === 'Available' && !item.isModerated && !item.isOnLoan))
      setNotice('Offer withdrawn. The item can be offered again.')
    } catch (cause) { setError(readAuthError(cause, 'Could not withdraw your offer.').messages.join(' ')) }
    finally { setBusy(false) }
  }

  function pageHref(nextPage: number) {
    const next = new URLSearchParams(queryKey)
    next.set('page', String(nextPage))
    return `/community-requests?${next}`
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Community request board</p><h1>What does your community need?</h1><p>Ask for an item that is not listed yet, or discover what a neighbor is looking for.</p></div><Link className="button button-outline" to="/listings">Browse items <ArrowRight size={17} aria-hidden="true" /></Link></div>
    {error && <FormMessages errors={[error]} />}
    {notice && <p role="status" className="community-notice">{notice}</p>}
    <form className="community-filters" onSubmit={applyFilters}>
      <div className="field"><label htmlFor="need-search">Search needs</label><input id="need-search" name="search" defaultValue={searchParams.get('search') ?? ''} placeholder="What are people looking for?" /></div>
      <div className="field"><label htmlFor="need-category">Category</label><select id="need-category" name="categoryId" defaultValue={searchParams.get('categoryId') ?? ''}><option value="">All categories</option>{categories.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></div>
      <div className="field"><label htmlFor="need-city">City</label><input id="need-city" name="city" defaultValue={searchParams.get('city') ?? ''} placeholder="Any city" /></div>
      <button className="button button-primary" type="submit">Apply filters</button>
    </form>
    <section className="community-section" aria-labelledby="open-needs"><div className="community-section-header"><p className="eyebrow">Community board</p><h2 id="open-needs">Open requests</h2><p>See what neighbors are looking for and offer an item you can share.</p></div>
      {publicLoadError ? <div className="community-load-error"><FormMessages errors={[publicLoadError]} />
        <button className="button button-outline" type="button" onClick={() => { setPublicRequests(null); setPublicLoadError(''); setPublicRetry(value => value + 1) }}>Try loading again</button></div>
        : !publicRequests && <p role="status">Loading community requests…</p>}
      {publicRequests && !publicLoadError && (publicRequests.items.length ? <div className="community-grid">{publicRequests.items.map(item => <article className="community-card" key={item.id}>
        <span className="listing-pill">{item.categoryName}</span><h3>{item.title}</h3><p>{item.description}</p>
        <div className="community-card-foot"><span><MapPin size={15} aria-hidden="true" /> {item.city}</span><Link className="text-link" to={`/members/${item.requesterId}`}>{item.requesterName}</Link></div>
        {status === 'authenticated' && profile?.userId !== item.requesterId && <div className="community-offer">
          {offerFor === item.id ? <form onSubmit={event => { void offer(event, item.id) }}>
            <p className="community-offer-help">Offer an item you have listed. This starts a private conversation. The requester must open the listing and send a borrowing request before handover and return controls become available.</p>
            <div className="field"><label htmlFor={`offer-listing-${item.id}`}>Your listed item</label><select id={`offer-listing-${item.id}`} name="listingId" required key={offerListings.length} defaultValue={returningRequestId === item.id ? returningListingId ?? '' : ''}><option value="" disabled>Choose a listing</option>{offerListings.map(listing => <option key={listing.id} value={listing.id}>{listing.title}</option>)}</select></div>
            <div className="field"><label htmlFor={`offer-message-${item.id}`}>Message to requester</label><textarea id={`offer-message-${item.id}`} name="message" required minLength={10} maxLength={700} rows={3} placeholder="How could your item help?" /></div>
            <button className="button button-primary" type="submit" disabled={busy || offerListings.length === 0}>Send offer</button>
            <Link className="text-link" to={`/listings/new?offerRequestId=${item.id}&needTitle=${encodeURIComponent(item.title)}`}>Item not listed yet? List it first <ArrowRight size={15} aria-hidden="true" /></Link>
          </form> : <button className="text-link" type="button" onClick={() => setOfferFor(item.id)}>Offer an item</button>}
        </div>}
      </article>)}</div> : <p className="listing-empty">No open requests match these filters.</p>)}
      {publicRequests && !publicLoadError && <PageNav current={publicRequests.page} total={publicRequests.totalCount} pageSize={publicRequests.pageSize} href={pageHref} ariaLabel="Community request pages" />}
    </section>
    {status === 'authenticated' && <section className="community-section" aria-labelledby="my-offers"><div className="community-section-header"><p className="eyebrow">Items you offered</p><h2 id="my-offers">Your open offers</h2><p>Follow up on items you have offered to other members.</p></div>
      {myOffers.length ? <div className="community-grid">{myOffers.map(offer => <article className="community-card" key={offer.id}>
        <span className="listing-pill">Offered</span><h3>{offer.listingTitle}</h3><p>For “{offer.requestTitle}”</p>
        <div className="community-offer-actions"><Link className="text-link" to={`/messages/${offer.threadId}`}>Open conversation</Link><button className="text-link" type="button" disabled={busy} onClick={() => { void withdraw(offer) }}>Withdraw offer</button></div>
      </article>)}</div> : <p>No open offers.</p>}
    </section>}
    {status === 'authenticated' ? <><section className="community-section" aria-labelledby="my-needs"><div className="community-section-header"><p className="eyebrow">Needs you posted</p><h2 id="my-needs">Your requests</h2><p>Manage the requests you have shared with your community.</p></div>
      {mine && (mine.items.length ? <div className="community-grid">{mine.items.map(item => <article className="community-card" key={item.id}>
        <span className="listing-pill">{item.isClosed ? 'Closed' : 'Open'}</span><h3>{item.title}</h3><p>{item.description}</p>
        {item.isModerated && <p>Hidden by moderation. Contact an administrator for review.</p>}
        <button className="text-link" type="button" disabled={busy} onClick={() => { void toggle(item) }}>{item.isClosed ? 'Reopen request' : 'Close request'}</button>
      </article>)}</div> : <p>You have not posted a request yet.</p>)}
    </section>
    <section className="community-section community-create-section" aria-labelledby="ask-community"><div className="community-section-header"><p className="eyebrow">Post a new need</p><h2 id="ask-community">Ask your community</h2><p>Looking for something that is not listed? Tell neighbors what you need.</p></div>
      <form className="community-create" onSubmit={submit}><p>Describe the item you need. Share only your city, not your address or contact details.</p>
        <div className="field"><label htmlFor="new-need-category">Category</label><select id="new-need-category" name="categoryId" required defaultValue=""><option value="" disabled>Choose a category</option>{categories.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select></div>
        <div className="field"><label htmlFor="new-need-title">Item needed</label><input id="new-need-title" name="title" minLength={5} maxLength={120} required placeholder="For example, a sewing machine" /></div>
        <div className="field"><label htmlFor="new-need-description">What do you need it for?</label><textarea id="new-need-description" name="description" minLength={10} maxLength={1000} required rows={4} /></div>
        <div className="field"><label htmlFor="new-need-city">City</label><input id="new-need-city" name="city" minLength={2} maxLength={100} required placeholder="City only" /></div>
        <button className="button button-primary" type="submit" disabled={busy}><Plus size={17} aria-hidden="true" /> Post request</button>
      </form>
    </section></> : <p className="community-signin"><Link className="text-link" to="/login" state={{ from: '/community-requests' }}>Log in to post an item request</Link></p>}
  </ItemShell>
}
