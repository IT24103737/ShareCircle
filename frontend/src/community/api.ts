import axios from 'axios'

export interface CommunityRequest {
  id: string
  requesterId: string
  requesterName: string
  categoryId: string
  categoryName: string
  title: string
  description: string
  city: string
  isClosed: boolean
  isModerated?: boolean
  createdAt: string
  updatedAt: string
}

export interface CommunityRequestPage {
  items: CommunityRequest[]
  page: number
  pageSize: number
  totalCount: number
}

export interface CommunityRequestInput {
  categoryId: string
  title: string
  description: string
  city: string
}

export interface CommunityOffer {
  id: string
  requestId: string
  requestTitle: string
  listingId: string
  listingTitle: string
  threadId: string
  createdAt: string
}

const api = axios.create({ baseURL: '/api/community-requests', timeout: 15000 })
const bearer = (token: string) => ({ Authorization: `Bearer ${token}` })

export async function getCommunityRequests(query: URLSearchParams) {
  return (await api.get<CommunityRequestPage>(`?${query.toString()}`)).data
}

export async function getMyCommunityRequests(token: string, page = 1) {
  return (await api.get<CommunityRequestPage>('/mine', { headers: bearer(token), params: { page } })).data
}

export async function createCommunityRequest(token: string, input: CommunityRequestInput) {
  return (await api.post<CommunityRequest>('', input, { headers: bearer(token) })).data
}

export async function setCommunityRequestClosed(token: string, id: string, closed: boolean) {
  return (await api.post<CommunityRequest>(`/${encodeURIComponent(id)}/${closed ? 'close' : 'reopen'}`,
    undefined, { headers: bearer(token) })).data
}

export async function offerCommunityItem(token: string, requestId: string, listingId: string, message: string) {
  return (await api.post<{ threadId: string }>(`/${encodeURIComponent(requestId)}/offers`,
    { listingId, message }, { headers: bearer(token) })).data
}

export async function getMyCommunityOffers(token: string) {
  return (await api.get<CommunityOffer[]>('/offers/mine', { headers: bearer(token) })).data
}

export async function withdrawCommunityOffer(token: string, id: string) {
  await api.post(`/offers/${encodeURIComponent(id)}/withdraw`, undefined, { headers: bearer(token) })
}
