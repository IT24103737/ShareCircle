import { ArrowLeft, ArrowRight, MessageSquare, Send } from 'lucide-react'
import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { readAuthError } from '../auth/api'
import { useAuth } from '../auth/session'
import { FormMessages } from '../components/AuthLayout'
import { ItemShell, PageNav } from '../items/ItemPages'
import { useNotifications } from '../notifications/session'
import { getMessageThread, getMessageThreads, sendDirectMessage } from './api'
import type { DirectMessagePage, MessageThreadPage } from './api'
import './messages.css'

function pageFrom(value: string | null) {
  const page = Number(value ?? 1)
  return Number.isSafeInteger(page) && page > 0 ? page : 1
}

export function MessagesPage() {
  const { id } = useParams()
  const [searchParams] = useSearchParams()
  const page = pageFrom(searchParams.get('page'))
  const { accessToken, profile } = useAuth()
  const { revision } = useNotifications()
  const [threads, setThreads] = useState<MessageThreadPage | null>(null)
  const [conversation, setConversation] = useState<DirectMessagePage | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let active = true
    if (!accessToken) return
    const load = id ? getMessageThread(accessToken, id, page).then(value => {
      if (active) { setConversation(value); setError('') }
    }) : getMessageThreads(accessToken, page).then(value => {
      if (active) { setThreads(value); setError('') }
    })
    void load.catch(cause => {
      if (active) setError(readAuthError(cause, 'Messages could not be loaded.').messages.join(' '))
    })
    return () => { active = false }
  }, [accessToken, id, page, revision])

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!accessToken || !id) return
    const form = event.currentTarget
    const body = String(new FormData(form).get('body') ?? '').trim()
    if (!body) return
    setBusy(true)
    setError('')
    try {
      await sendDirectMessage(accessToken, id, body)
      form.reset()
      setConversation(await getMessageThread(accessToken, id, 1))
    } catch (cause) {
      setError(readAuthError(cause, 'Could not send your message.').messages.join(' '))
    } finally {
      setBusy(false)
    }
  }

  return <ItemShell>
    <div className="items-heading"><div><p className="eyebrow">Private conversations</p><h1>Messages</h1><p>Talk with members about listed items without sharing your email or phone number.</p></div><Link className="button button-outline" to="/listings">Browse listings <ArrowRight size={17} aria-hidden="true" /></Link></div>
    {error && <FormMessages errors={[error]} />}
    {id ? <>
      <Link className="text-link" to="/messages"><ArrowLeft size={16} aria-hidden="true" /> All conversations</Link>
      {!conversation && !error && <p role="status">Loading conversation…</p>}
      {conversation && <section className="message-conversation" aria-label="Conversation">
        <h2>{conversation.thread.listingTitle}</h2>
        <p>With <Link className="text-link" to={`/members/${conversation.thread.otherMemberId}`}>{conversation.thread.otherMemberName}</Link></p>
        <div className="message-next-step"><p>Agreed to share this item? Open its listing and use the normal borrowing, donation, or exchange request. The owner then approves it and both members complete the handover steps.</p><Link className="button button-outline" to={`/listings/${conversation.thread.listingId}`}>Open item listing <ArrowRight size={16} aria-hidden="true" /></Link></div>
        <div className="message-stream">{conversation.items.length ? [...conversation.items].reverse().map(message =>
          <div className={`message-bubble ${message.senderId === profile?.userId ? 'mine' : ''}`} key={message.id}>
            <p>{message.body}</p><time dateTime={message.createdAt}>{new Date(message.createdAt).toLocaleString()}</time>
          </div>) : <p className="listing-empty">No messages yet. Say hello about the item.</p>}</div>
        {conversation.totalCount > conversation.page * conversation.pageSize && <Link className="text-link" to={`/messages/${id}?page=${page + 1}`}>View older messages</Link>}
        {conversation.page > 1 && <Link className="text-link" to={`/messages/${id}`}>Newest messages</Link>}
        <form className="message-compose" onSubmit={send}><label htmlFor="message-body">Your message</label>
          <textarea id="message-body" name="body" maxLength={1000} required rows={3} placeholder="Ask about the item or arrange a handover" />
          <button className="button button-primary" type="submit" disabled={busy}>{busy ? 'Sending…' : <><Send size={16} aria-hidden="true" /> Send message</>}</button>
        </form>
      </section>}
    </> : <>
      {!threads && !error && <p role="status">Loading conversations…</p>}
      {threads && (threads.items.length ? <div className="message-thread-list">{threads.items.map(thread =>
        <Link className="message-thread-card" to={`/messages/${thread.id}`} key={thread.id}>
          <MessageSquare size={22} aria-hidden="true" /><span><strong>{thread.listingTitle}</strong><small>{thread.otherMemberName}</small><span>{thread.lastMessagePreview ?? 'Start the conversation'}</span><small className="message-thread-date">{thread.lastMessagePreview ? 'Last message' : 'Started'}: <time dateTime={thread.updatedAt}>{new Date(thread.updatedAt).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</time></small></span><ArrowRight size={18} aria-hidden="true" />
        </Link>)}</div> : <p className="listing-empty">No conversations yet. Open another member's listing to message its owner.</p>)}
      {threads && <PageNav current={threads.page} total={threads.totalCount} pageSize={threads.pageSize} href={next => `/messages?page=${next}`} ariaLabel="Conversation pages" />}
    </>}
  </ItemShell>
}
