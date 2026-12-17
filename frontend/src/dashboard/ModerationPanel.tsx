import axios from 'axios'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { readAuthError } from '../auth/api'

interface Member { id: string; displayName: string; isActive: boolean; isAdmin: boolean }
interface Listing { id: string; title: string; isModerated: boolean; status: string }
interface Page<T> { items: T[]; page: number; totalCount: number }

export function ModerationPanel({ token }: { token: string }) {
  const [page, setPage] = useState(1)
  const [revision, setRevision] = useState(0)
  const [data, setData] = useState<{ token: string; page: number; members: Page<Member>; listings: Page<Listing> } | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const current = data?.token === token && data.page === page ? data : null
  useEffect(() => {
    let active = true
    const config = { headers: { Authorization: `Bearer ${token}` }, params: { page }, timeout: 15000 }
    void Promise.all([
      axios.get<Page<Member>>('/api/moderation/members', config),
      axios.get<Page<Listing>>('/api/moderation/listings', config),
    ]).then(([members, listings]) => {
      if (active) setData({ token, page, members: members.data, listings: listings.data })
    }, () => { if (active) setError('Moderation data could not be loaded.') })
    return () => { active = false }
  }, [token, page, revision])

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
    {current && <>
      <h3>Members</h3>
      {current.members.items.map(member => <article className="account-card" key={member.id}>
        <strong>{member.displayName}</strong><p>Member ID {member.id}</p>
        <p>{member.isActive ? 'Active' : 'Suspended'}{member.isAdmin ? ' · Administrator' : ''}</p>
        {!member.isAdmin && <form onSubmit={event => void submit(event, 'members', member.id, member.isActive)}>
          <label>Moderation reason<input name="reason" minLength={3} maxLength={500} required /></label>
          <button className="button button-outline" disabled={busy}>{member.isActive ? 'Suspend member' : 'Reactivate member'}</button>
        </form>}
      </article>)}
      <h3>Listings</h3>
      {current.listings.items.map(listing => <article className="account-card" key={listing.id}>
        <strong>{listing.title}</strong><p>{listing.status} · {listing.isModerated ? 'Hidden by moderation' : 'Allowed'}</p>
        <form onSubmit={event => void submit(event, 'listings', listing.id, !listing.isModerated)}>
          <label>Moderation reason<input name="reason" minLength={3} maxLength={500} required /></label>
          <button className="button button-outline" disabled={busy}>{listing.isModerated ? 'Allow listing' : 'Hide listing'}</button>
        </form>
      </article>)}
      <nav aria-label="Moderation pages">
        <button className="button button-outline" disabled={busy || page === 1} onClick={() => setPage(value => value - 1)}>Previous</button>
        <span> Page {page} </span>
        <button className="button button-outline" disabled={busy || page * 20 >= Math.max(current.members.totalCount, current.listings.totalCount)} onClick={() => setPage(value => value + 1)}>Next</button>
      </nav>
    </>}
  </section>
}
