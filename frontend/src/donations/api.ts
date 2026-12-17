import axios from 'axios'

export type DonationStatus = 'Pending' | 'Approved' | 'Declined' | 'Cancelled' | 'Completed'
export type DonationAction = 'approve' | 'decline' | 'cancel' | 'handover/confirm-owner' | 'handover/confirm-receipt'

export interface DonationRequest {
  id: string
  listingId: string
  listingTitle: string
  ownerId: string
  recipientId: string
  status: DonationStatus
  ownerHandoverConfirmed: boolean
  createdAt: string
  updatedAt: string
}

export interface DonationRequestPage {
  items: DonationRequest[]
  page: number
  pageSize: number
  totalCount: number
}

const api = axios.create({ baseURL: '/api/donations', timeout: 15000 })
const bearer = (token: string) => ({ Authorization: `Bearer ${token}` })

export async function createDonationRequest(token: string, listingId: string) {
  return (await api.post<DonationRequest>('', { listingId }, { headers: bearer(token) })).data
}

export async function getDonationRequests(token: string, direction: 'outgoing' | 'incoming', page: number) {
  return (await api.get<DonationRequestPage>(`/${direction}`, { headers: bearer(token), params: { page } })).data
}

export async function changeDonationRequest(token: string, id: string, action: DonationAction) {
  return (await api.post<DonationRequest>(`/${encodeURIComponent(id)}/${action}`, undefined, { headers: bearer(token) })).data
}
