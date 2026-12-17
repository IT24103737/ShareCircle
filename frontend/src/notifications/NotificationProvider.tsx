import { useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/session'
import { getNotifications, markCategoryRead, markNotificationsSeen } from './api'
import type { MemberNotification, NotificationCategory, NotificationSnapshot } from './api'
import { NotificationContext } from './session'
import './notifications.css'

const empty: NotificationSnapshot = { borrowingUnread: 0, donationsUnread: 0, exchangesUnread: 0, messagesUnread: 0, items: [] }

function categoryForPath(path: string): NotificationCategory | null {
  if (path === '/borrowing') return 'Borrowing'
  if (path === '/donations') return 'Donations'
  if (path === '/exchanges') return 'Exchanges'
  if (path === '/messages' || path.startsWith('/messages/')) return 'Messages'
  return null
}

export function NotificationProvider({ children }: { children: ReactNode }) {
  const { accessToken } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const [snapshotState, setSnapshotState] = useState<{ token: string; data: NotificationSnapshot } | null>(null)
  const [toastState, setToastState] = useState<{ token: string; item: MemberNotification } | null>(null)
  const [revision, setRevision] = useState(0)
  const polling = useRef(false)

  useEffect(() => {
    if (!accessToken) return
    let active = true
    async function poll() {
      if (!active || !accessToken || polling.current) return
      polling.current = true
      try {
        const current = await getNotifications(accessToken)
        if (!active) return
        setSnapshotState({ token: accessToken, data: current })
        const fresh = current.items.filter(item => !item.seen)
        if (fresh.length) {
          await markNotificationsSeen(accessToken, fresh.map(item => item.id))
          if (active) {
            setToastState({ token: accessToken, item: fresh[0] })
            setRevision(value => value + 1)
          }
        }
      } catch {
        // The next poll or session refresh retries transient API failures.
      } finally {
        polling.current = false
      }
    }
    const start = window.setTimeout(() => { void poll() }, 0)
    const timer = window.setInterval(() => { if (!document.hidden) void poll() }, 15000)
    const onVisible = () => { if (!document.hidden) void poll() }
    document.addEventListener('visibilitychange', onVisible)
    return () => {
      active = false
      window.clearTimeout(start)
      window.clearInterval(timer)
      document.removeEventListener('visibilitychange', onVisible)
    }
  }, [accessToken])

  const category = categoryForPath(location.pathname)
  useEffect(() => {
    if (!accessToken || !category) return
    let active = true
    void markCategoryRead(accessToken, category).then(async () => {
      const current = await getNotifications(accessToken)
      if (active) setSnapshotState({ token: accessToken, data: current })
    }).catch(() => { /* The next poll retries. */ })
    return () => { active = false }
  }, [accessToken, category, revision])

  function openToast() {
    if (!toastState) return
    navigate(toastState.item.targetPath)
    setToastState(null)
  }

  const snapshot = snapshotState?.token === accessToken ? snapshotState.data : empty
  const toast = toastState?.token === accessToken ? toastState.item : null

  return <NotificationContext.Provider value={{
    borrowingUnread: snapshot.borrowingUnread,
    donationsUnread: snapshot.donationsUnread,
    exchangesUnread: snapshot.exchangesUnread,
    messagesUnread: snapshot.messagesUnread,
    revision,
  }}>
    {children}
    {accessToken && toast && <aside className="notification-toast" role="status" aria-live="polite">
      <div><strong>New activity</strong><p>{toast.message}</p></div>
      <div className="notification-toast-actions">
        <button className="text-link" type="button" onClick={openToast}>{toast.category === 'Messages' ? 'View messages' : 'View request'}</button>
        <button className="text-link" type="button" onClick={() => setToastState(null)}>Dismiss</button>
      </div>
    </aside>}
  </NotificationContext.Provider>
}
