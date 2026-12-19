import axios from 'axios'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { readAuthError } from '../auth/api'

interface Member { id: string; displayName: string; isActive: boolean; isAdmin: boolean }
interface Listing { id: string; title: string; isModerated: boolean; status: string }
interface CommunityRequest { id: string; title: string; isModerated: boolean; isClosed: boolean }
interface Page<T> { items: T[]; page: number; totalCount: number }

export function ModerationPanel({ token }: { token: string }) {
  const [memberPage, setMemberPage] = useState(1)
  const [listingPage, setListingPage] = useState(1)
  const [communityPage, setCommunityPage] = useState(1)
  const [revision, setRevision] = useState(0)
  const [data, setData] = useState<{ token: string; memberPage: number; listingPage: number; communityPage: number; members: Page<Member>; listings: Page<Listing>; community: Page<CommunityRequest> } | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const current = data?.token === token && data.memberPage === memberPage && data.listingPage === listingPage && data.communityPage === communityPage ? data : null
  useEffect(() => {
    let active = true
    const config = { headers: { Authorization: `Bearer ${token}` }, timeout: 15000 }
    void Promise.all([
      axios.get<Page<Member>>('/api/moderation/members', { ...config, params: { page: memberPage } }),
      axios.get<Page<Listing>>('/api/moderation/listings', { ...config, params: { page: listingPage } }),
      axios.get<Page<CommunityRequest>>('/api/moderation/community-requests', { ...config, params: { page: communityPage } }),
    ]).then(([members, listings, community]) => {
      if (active) setData({ token, memberPage, listingPage, communityPage, members: members.data, listings: listings.data, community: community.data })
    }, () => { if (active) setError('Moderation data could not be loaded.') })
    return () => { active = false }
  }, [token, memberPage, listingPage, communityPage, revision])

  async function submit(event: FormEvent<HTMLFormElement>, type: string, id: string, restricted: boolean) {
    event.preventDefault()
    const form = event.currentTarget
    const reason = String(new FormData(form).get('reason') ?? '').trim()
    if (reason.length < 3) { setError('Enter a reason of at least 3 characters.'); return }
    setBusy(true)
    setError('')
    try {
      await axios.put(`/api/moderation/${type}/${encodeURIComponent(id)}`, { restricted, reason },
        { headers: { Authorization: `Bearer ${token}` }, timeout: 15000 })
      form.reset()
      setRevision(value => value + 1)
    } catch (cause) {
      setError(readAuthError(cause, 'The moderation action could not be saved.').messages.join(' '))
    } finally { setBusy(false) }
  }

  return <section className="dashboard-summary">
    <h2>Member and listing moderation</h2>
    {error && <p role="alert">{error}</p>}
    {!current && !error && <p role="status">Loading moderation data…</p>}
    {current && <div className="moderation-columns">
      <section className="moderation-column" aria-labelledby="moderation-members-heading">
      <h3 id="moderation-members-heading">Members</h3>
      {current.members.items.map(member => <article className="account-card" key={member.id}>
        <strong>{member.displayName}</strong><p>Member ID {member.id}</p>
        <p>{member.isActive ? 'Active' : 'Suspended'}{member.isAdmin ? ' · Administrator' : ''}</p>
        {!member.isAdmin && <form onSubmit={event => void submit(event, 'members', member.id, member.isActive)}>
          <label>Moderation reason<input name="reason" minLength={3} maxLength={500} required /></label>
          <button className="button button-outline" disabled={busy}>{member.isActive ? 'Suspend member' : 'Reactivate member'}</button>
        </form>}
      </article>)}
      <nav aria-label="Member pages">
        <button className="button button-outline" disabled={busy || memberPage === 1} onClick={() => setMemberPage(value => value - 1)}>Previous members</button>
        <span> Page {memberPage} </span>
        <button className="button button-outline" disabled={busy || memberPage * 20 >= current.members.totalCount} onClick={() => setMemberPage(value => value + 1)}>Next members</button>
      </nav>
      </section>
      <section className="moderation-column" aria-labelledby="moderation-listings-heading">
      <h3 id="moderation-listings-heading">Listings</h3>
      {current.listings.items.map(listing => <article className="account-card" key={listing.id}>
        <strong>{listing.title}</strong><p>{listing.status} · {listing.isModerated ? 'Hidden by moderation' : 'Allowed'}</p>
        <form onSubmit={event => void submit(event, 'listings', listing.id, !listing.isModerated)}>
          <label>Moderation reason<input name="reason" minLength={3} maxLength={500} required /></label>
          <button className="button button-outline" disabled={busy}>{listing.isModerated ? 'Allow listing' : 'Hide listing'}</button>
        </form>
      </article>)}
      <nav aria-label="Listing pages">
        <button className="button button-outline" disabled={busy || listingPage === 1} onClick={() => setListingPage(value => value - 1)}>Previous listings</button>
        <span> Page {listingPage} </span>
        <button className="button button-outline" disabled={busy || listingPage * 20 >= current.listings.totalCount} onClick={() => setListingPage(value => value + 1)}>Next listings</button>
      </nav>
      </section>
      <section className="moderation-column moderation-community" aria-labelledby="moderation-community-heading">
      <h3 id="moderation-community-heading">Community requests</h3>
      {current.community.items.map(item => <article className="account-card" key={item.id}>
        <strong>{item.title}</strong><p>{item.isClosed ? 'Closed' : 'Open'} · {item.isModerated ? 'Hidden by moderation' : 'Allowed'}</p>
        <form onSubmit={event => void submit(event, 'community-requests', item.id, !item.isModerated)}>
          <label>Moderation reason<input name="reason" minLength={3} maxLength={500} required /></label>
          <button className="button button-outline" disabled={busy}>{item.isModerated ? 'Allow community request' : 'Hide community request'}</button>
        </form>
      </article>)}
      <nav aria-label="Community request pages">
        <button className="button button-outline" disabled={busy || communityPage === 1} onClick={() => setCommunityPage(value => value - 1)}>Previous requests</button>
        <span> Page {communityPage} </span>
        <button className="button button-outline" disabled={busy || communityPage * 20 >= current.community.totalCount} onClick={() => setCommunityPage(value => value + 1)}>Next requests</button>
      </nav>
      </section>
    </div>}
  </section>
}
