import { ArrowLeft, ArrowRight, MapPin, UserRound } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { getListings } from '../items/api'
import type { ListingPage } from '../items/api'
import { ItemShell, ListingCard, PageNav } from '../items/ItemPages'
import { createMemberReview, getMemberReviews, getMyPublicProfile, getPublicProfile, getReviewOpportunities, updateMyPublicProfile } from './api'
import type { PublicProfile, PublicProfileInput, ReviewPage, ReviewOpportunity } from './api'
import './profiles.css'

export function PublicProfilePage() {
  const { id } = useParams()
  const { profile: account, accessToken } = useAuth()
  const [searchParams] = useSearchParams()
  const pageValue = Number(searchParams.get('page') ?? 1)
  const page = Number.isSafeInteger(pageValue) && pageValue > 0 ? pageValue : 1
  const [profile, setProfile] = useState<PublicProfile | null>(null)
  const [listings, setListings] = useState<ListingPage | null>(null)
  const [listingsError, setListingsError] = useState('')
  const [listingsRetry, setListingsRetry] = useState(0)
  const [error, setError] = useState('')
  const [reviews, setReviews] = useState<ReviewPage | null>(null)
  const [opportunities, setOpportunities] = useState<ReviewOpportunity[]>([])
  const [reviewError, setReviewError] = useState('')
  const [reviewBusy, setReviewBusy] = useState(false)

  useEffect(() => {
    let active = true
    if (id) void getMemberReviews(id).then(result => { if (active) setReviews(result) }, () => { if (active) setReviews(null) })
    return () => { active = false }
  }, [id])

  useEffect(() => {
    let active = true
    if (accessToken && id && account?.userId !== id) void getReviewOpportunities(accessToken).then(
      result => { if (active) setOpportunities(result.filter(item => item.reviewedUserId === id)) },
      () => { if (active) setOpportunities([]) },
    )
    return () => { active = false }
  }, [accessToken, id, account?.userId])

  async function submitReview(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken || !id) return
    const form = event.currentTarget
    const values = new FormData(form)
    const transaction = opportunities.find(item => `${item.transactionType}:${item.transactionId}` === values.get('transaction'))
    if (!transaction) return
    setReviewBusy(true)
    setReviewError('')
    try {
      await createMemberReview(accessToken, { transactionType: transaction.transactionType, transactionId: transaction.transactionId,
        rating: Number(values.get('rating')), comment: String(values.get('comment') ?? '') })
      setReviews(await getMemberReviews(id))
      setOpportunities(current => current.filter(item => item.transactionId !== transaction.transactionId))
      form.reset()
    } catch (cause) { setReviewError(readAuthError(cause, 'Your review could not be saved.').messages.join(' ')) }
    finally { setReviewBusy(false) }
  }

  useEffect(() => {
    let active = true
    if (id) void getPublicProfile(id).then(
      (result) => { if (active) { setProfile(result); setError('') } },
      () => { if (active) { setProfile(null); setError('This member profile is unavailable.') } },
    )
    return () => { active = false }
  }, [id])

  useEffect(() => {
    let active = true
    if (id) void getListings(new URLSearchParams({ ownerId: id, page: String(page) })).then(
      (result) => { if (active) { setListings(result); setListingsError('') } },
      () => { if (active) setListingsError('Public listings could not be loaded.') },
    )
    return () => { active = false }
  }, [id, page, listingsRetry])

  return <ItemShell>
    <Link className="text-link" to="/listings"><ArrowLeft size={16} aria-hidden="true" /> Back to listings</Link>
    {error && <FormMessages errors={[error]} />}
    {!error && !profile && <p role="status">Loading member profile…</p>}
    {profile && <>
      <section className="public-profile-card" aria-labelledby="member-name">
        <div className="public-profile-avatar"><UserRound size={36} aria-hidden="true" /></div>
        <div><p className="eyebrow">ShareCircle member</p><h1 id="member-name">{profile.displayName}</h1><p className="public-profile-since">Member since {new Date(profile.memberSince).toLocaleDateString(undefined, { year: 'numeric', month: 'long' })}</p>
          {profile.city && <p className="public-profile-city"><MapPin size={16} aria-hidden="true" /> {profile.city}</p>}
          {profile.bio && <p className="public-profile-bio">{profile.bio}</p>}
          <div className="trust-summary" aria-label="Community trust">
            <div><strong>{profile.trustScore === null ? 'Building trust' : `${profile.trustScore} / 100`}</strong><span>Community trust score</span></div>
            <div><strong>{profile.completedHandovers}</strong><span>Completed handovers</span></div>
            <div><strong>{profile.reviewCount}</strong><span>Member reviews</span></div>
          </div>
          <p className="trust-explanation">Based on completed handovers and ratings from other members. A new member has no score yet.</p>
          {account?.userId === profile.userId && <Link className="text-link" to="/profile/edit">Edit public profile <ArrowRight size={15} aria-hidden="true" /></Link>}
        </div>
      </section>
      <div className="public-profile-listing-title"><h2>Public listings</h2><span>{profile.publicListingCount} {profile.publicListingCount === 1 ? 'item' : 'items'}</span></div>
      {listingsError ? <div className="public-profile-load-error"><FormMessages errors={[listingsError]} />
        <button className="button button-outline" type="button" onClick={() => { setListings(null); setListingsError(''); setListingsRetry(value => value + 1) }}>Try loading again</button></div>
        : !listings && <p role="status">Loading listings…</p>}
      {listings && !listingsError && (listings.items.length ? <div className="listing-grid">{listings.items.map((item) => <ListingCard key={item.id} listing={item} />)}</div> : <p className="listing-empty">No public listings yet.</p>)}
      {listings && !listingsError && <PageNav current={listings.page} total={listings.totalCount} pageSize={listings.pageSize} href={(next) => `/members/${profile.userId}?page=${next}`} />}
      <section className="public-profile-reviews"><h2>Member reviews</h2>
        {reviews && <p>{reviews.totalCount} {reviews.totalCount === 1 ? 'review' : 'reviews'}{reviews.averageRating !== null ? ` · ${reviews.averageRating.toFixed(1)} out of 5` : ''}</p>}
        {reviews?.items.map(review => <article className="public-profile-review" key={review.id}>
          <strong>{review.rating} / 5 · {review.reviewerName}</strong>
          <p>{review.comment ?? 'No written comment.'}</p>
          <small>{review.transactionType} · {new Date(review.createdAt).toLocaleDateString()}</small>
        </article>)}
        {reviews?.totalCount === 0 && <p>No reviews yet.</p>}
      </section>
      {opportunities.length > 0 && <form className="listing-editor" onSubmit={submitReview}>
        <h2>Review this member</h2><p>You can review a completed transaction once.</p>
        {reviewError && <FormMessages errors={[reviewError]} />}
        <div className="field"><label htmlFor="review-transaction">Completed transaction</label><select id="review-transaction" name="transaction" required>
          {opportunities.map(item => <option key={`${item.transactionType}:${item.transactionId}`} value={`${item.transactionType}:${item.transactionId}`}>{item.transactionType}: {item.itemTitle}</option>)}
        </select></div>
        <div className="field"><label htmlFor="review-rating">Rating</label><select id="review-rating" name="rating" required>{[5, 4, 3, 2, 1].map(value => <option key={value} value={value}>{value} stars</option>)}</select></div>
        <div className="field"><label htmlFor="review-comment">Comment (optional)</label><textarea id="review-comment" name="comment" maxLength={500} rows={3} /></div>
        <button className="button button-primary" disabled={reviewBusy}>{reviewBusy ? 'Saving…' : 'Post review'}</button>
      </form>}
    </>}
  </ItemShell>
}

export function EditPublicProfilePage() {
  const { accessToken } = useAuth()
  const navigate = useNavigate()
  const [profile, setProfile] = useState<PublicProfile | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let active = true
    if (accessToken) void getMyPublicProfile(accessToken).then(
      (result) => { if (active) setProfile(result) },
      (cause) => { if (active) setError(readAuthError(cause, 'Your public profile could not be loaded.').messages.join(' ')) },
    )
    return () => { active = false }
  }, [accessToken])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken) return
    const values = new FormData(event.currentTarget)
    const input: PublicProfileInput = {
      displayName: String(values.get('displayName') ?? '').trim(),
      bio: String(values.get('bio') ?? '').trim(),
      city: String(values.get('city') ?? '').trim(),
    }
    setBusy(true)
    setError('')
    try {
      const saved = await updateMyPublicProfile(accessToken, input)
      navigate(`/members/${saved.userId}`)
    } catch (cause) {
      setError(readAuthError(cause, 'Your public profile could not be saved.').messages.join(' '))
    } finally {
      setBusy(false)
    }
  }

  return <ItemShell>
    <Link className="text-link" to="/dashboard"><ArrowLeft size={16} aria-hidden="true" /> Back to dashboard</Link>
    <div className="items-heading"><div><p className="eyebrow">Your community identity</p><h1>Edit public profile</h1><p>Only the details you enter here appear on your public member page.</p></div></div>
    {error && <FormMessages errors={[error]} />}
    {!error && !profile && <p role="status">Loading your public profile…</p>}
    {profile && <form className="listing-editor" onSubmit={submit}>
      <div className="field"><label htmlFor="public-name">Public display name</label><input id="public-name" name="displayName" maxLength={80} defaultValue={profile.displayName === 'ShareCircle member' ? '' : profile.displayName} placeholder="How should members know you?" /><small>Leave blank to show “ShareCircle member”.</small></div>
      <div className="field"><label htmlFor="public-city">City</label><input id="public-city" name="city" maxLength={100} defaultValue={profile.city ?? ''} placeholder="City only" /><small>Do not enter your street address.</small></div>
      <div className="field"><label htmlFor="public-bio">Short bio</label><textarea id="public-bio" name="bio" maxLength={500} rows={5} defaultValue={profile.bio ?? ''} placeholder="What do you enjoy sharing?" /><small>Do not include your email or phone number.</small></div>
      <button className="button button-primary" type="submit" disabled={busy}>{busy ? 'Saving…' : 'Save public profile'} <ArrowRight size={17} aria-hidden="true" /></button>
    </form>}
  </ItemShell>
}
