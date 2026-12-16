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
import { getMyPublicProfile, getPublicProfile, updateMyPublicProfile } from './api'
import type { PublicProfile, PublicProfileInput } from './api'
import './profiles.css'

export function PublicProfilePage() {
  const { id } = useParams()
  const { profile: account } = useAuth()
  const [searchParams] = useSearchParams()
  const pageValue = Number(searchParams.get('page') ?? 1)
  const page = Number.isSafeInteger(pageValue) && pageValue > 0 ? pageValue : 1
  const [profile, setProfile] = useState<PublicProfile | null>(null)
  const [listings, setListings] = useState<ListingPage | null>(null)
  const [error, setError] = useState('')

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
      (result) => { if (active) setListings(result) },
      () => { if (active) setListings(null) },
    )
    return () => { active = false }
  }, [id, page])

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
          {account?.userId === profile.userId && <Link className="text-link" to="/profile/edit">Edit public profile <ArrowRight size={15} aria-hidden="true" /></Link>}
        </div>
      </section>
      <div className="public-profile-listing-title"><h2>Public listings</h2><span>{profile.publicListingCount} {profile.publicListingCount === 1 ? 'item' : 'items'}</span></div>
      {!listings && <p role="status">Loading listings…</p>}
      {listings && (listings.items.length ? <div className="listing-grid">{listings.items.map((item) => <ListingCard key={item.id} listing={item} />)}</div> : <p className="listing-empty">No public listings yet.</p>)}
      {listings && <PageNav current={listings.page} total={listings.totalCount} pageSize={listings.pageSize} href={(next) => `/members/${profile.userId}?page=${next}`} />}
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
