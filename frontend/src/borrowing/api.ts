import axios from 'axios'

export type BorrowStatus = 'Pending' | 'Approved' | 'Declined' | 'Cancelled'

export interface BorrowRequest {
  id: string
  listingId: string
  listingTitle: string
  ownerId: string
  borrowerId: string
  startDate: string
  endDate: string
  status: BorrowStatus
  createdAt: string
  updatedAt: string
}

export interface BorrowRequestPage {
  items: BorrowRequest[]
  page: number
  pageSize: number
  totalCount: number
}

export interface BorrowRequestInput {
  listingId: string
  startDate: string
  endDate: string
}

const api = axios.create({ baseURL: '/api/borrowing', timeout: 15000 })

function bearer(token: string) {
  return { Authorization: `Bearer ${token}` }
}

export async function createBorrowRequest(token: string, input: BorrowRequestInput) {
  return (await api.post<BorrowRequest>('', input, { headers: bearer(token) })).data
}

export async function getBorrowRequests(token: string, direction: 'outgoing' | 'incoming', page: number) {
  return (await api.get<BorrowRequestPage>(`/${direction}`, { headers: bearer(token), params: { page } })).data
}

export async function changeBorrowRequest(token: string, id: string, action: 'approve' | 'decline' | 'cancel') {
  return (await api.post<BorrowRequest>(`/${encodeURIComponent(id)}/${action}`, undefined, { headers: bearer(token) })).data
}
