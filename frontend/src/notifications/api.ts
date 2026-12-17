import axios from 'axios'

export type NotificationCategory = 'Borrowing' | 'Donations' | 'Exchanges' | 'Messages'

export interface MemberNotification {
  id: string
  category: NotificationCategory
  message: string
  targetPath: string
  createdAt: string
  seen: boolean
}

export interface NotificationSnapshot {
  borrowingUnread: number
  donationsUnread: number
  exchangesUnread: number
  messagesUnread: number
  items: MemberNotification[]
}

const api = axios.create({ baseURL: '/api/notifications', timeout: 15000 })
const bearer = (token: string) => ({ Authorization: `Bearer ${token}` })

export async function getNotifications(token: string) {
  return (await api.get<NotificationSnapshot>('', { headers: bearer(token) })).data
}

export async function markNotificationsSeen(token: string, ids: string[]) {
  await api.post('/seen', { ids }, { headers: bearer(token) })
}

export async function markCategoryRead(token: string, category: NotificationCategory) {
  await api.post(`/read/${category}`, undefined, { headers: bearer(token) })
}
