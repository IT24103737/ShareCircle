import axios from 'axios'
import { getMyListings } from '../items/api'
import type { Listing } from '../items/api'

export type ExchangeStatus = 'Pending' | 'Approved' | 'Declined' | 'Cancelled' | 'Completed'
export type ExchangeAction = 'approve' | 'decline' | 'cancel' | 'confirm'

export interface ExchangeRequest {
  id: string
  requestedListingId: string
  requestedListingTitle: string
  requestedOwnerId: string
  offeredListingId: string
  offeredListingTitle: string
  requesterId: string
  status: ExchangeStatus
  requesterConfirmed: boolean
  ownerConfirmed: boolean
  createdAt: string
  updatedAt: string
}

export interface ExchangeRequestPage {
  items: ExchangeRequest[]
  page: number
  pageSize: number
  totalCount: number
}

const api = axios.create({ baseURL: '/api/exchanges', timeout: 15000 })
const bearer = (token: string) => ({ Authorization: `Bearer ${token}` })

export async function getMyExchangeOffers(token: string): Promise<Listing[]> {
  const offers: Listing[] = []
  let page = 1
  while (true) {
    const result = await getMyListings(token, page, 100)
    offers.push(...result.items.filter(item => item.listingType === 'Exchange' && item.status === 'Available'))
    if (page * result.pageSize >= result.totalCount) return offers
    page++
  }
}

export async function createExchangeRequest(token: string, requestedListingId: string, offeredListingId: string) {
  return (await api.post<ExchangeRequest>('', { requestedListingId, offeredListingId }, { headers: bearer(token) })).data
}

export async function getExchangeRequests(token: string, direction: 'outgoing' | 'incoming', page: number) {
  return (await api.get<ExchangeRequestPage>(`/${direction}`, { headers: bearer(token), params: { page } })).data
}

export async function changeExchangeRequest(token: string, id: string, action: ExchangeAction) {
  return (await api.post<ExchangeRequest>(`/${encodeURIComponent(id)}/${action}`, undefined, { headers: bearer(token) })).data
}
