import axios from 'axios'

export interface MessageThreadSummary {
  id: string
  listingId: string
  listingTitle: string
  otherMemberId: string
  otherMemberName: string
  updatedAt: string
  lastMessagePreview: string | null
}

export interface MessageThreadPage {
  items: MessageThreadSummary[]
  page: number
  pageSize: number
  totalCount: number
}

export interface DirectMessage {
  id: string
  senderId: string
  body: string
  createdAt: string
}

export interface DirectMessagePage {
  thread: MessageThreadSummary
  items: DirectMessage[]
  page: number
  pageSize: number
  totalCount: number
}

const api = axios.create({ baseURL: '/api/messages', timeout: 15000 })
const bearer = (token: string) => ({ Authorization: `Bearer ${token}` })

export async function startMessageThread(token: string, listingId: string) {
  return (await api.post<MessageThreadSummary>('/threads', { listingId }, { headers: bearer(token) })).data
}

export async function getMessageThreads(token: string, page: number) {
  return (await api.get<MessageThreadPage>('/threads', { headers: bearer(token), params: { page } })).data
}

export async function getMessageThread(token: string, id: string, page: number) {
  return (await api.get<DirectMessagePage>(`/threads/${encodeURIComponent(id)}`, {
    headers: bearer(token), params: { page, pageSize: 50 },
  })).data
}

export async function sendDirectMessage(token: string, id: string, body: string) {
  return (await api.post<DirectMessage>(`/threads/${encodeURIComponent(id)}`, { body }, { headers: bearer(token) })).data
}
