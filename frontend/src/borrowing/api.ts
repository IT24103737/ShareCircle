import axios from 'axios'
import type { ItemCondition } from '../items/api'

export type BorrowStatus = 'Pending' | 'Approved' | 'Declined' | 'Cancelled' | 'Completed'
export type TransactionStatus = 'Reserved' | 'Active' | 'ReturnPending' | 'Completed' | 'Cancelled'
export type BorrowAction = 'approve' | 'decline' | 'cancel' | 'handover/confirm-owner' | 'handover/confirm-receipt' | 'return/request' | 'return/confirm'
export type BorrowRequestGroup = 'Ongoing' | 'Completed' | 'Closed'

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
  transactionStatus: TransactionStatus | null
  ownerHandoverConfirmed: boolean
  borrowerReceiptConfirmed: boolean
  returnConditionReported: boolean
  borrowerReturnConditionReported: boolean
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

export async function getBorrowRequests(token: string, direction: 'outgoing' | 'incoming', page: number, group?: BorrowRequestGroup) {
  return (await api.get<BorrowRequestPage>(`/${direction}`, { headers: bearer(token), params: { page, group } })).data
}

export async function getBorrowRequestPhoto(token: string, id: string): Promise<Blob | null> {
  try {
    return (await api.get<Blob>(`/${encodeURIComponent(id)}/photo`, {
      headers: bearer(token), responseType: 'blob',
    })).data
  } catch (error) {
    if (axios.isAxiosError(error) && error.response?.status === 404) return null
    throw error
  }
}

export async function changeBorrowRequest(token: string, id: string, action: BorrowAction) {
  return (await api.post<BorrowRequest>(`/${encodeURIComponent(id)}/${action}`, undefined, { headers: bearer(token) })).data
}

export async function recordReturnCondition(token: string, id: string, condition: ItemCondition, note: string, role: 'owner' | 'borrower' = 'owner') {
  return (await api.post<BorrowRequest>(`/${encodeURIComponent(id)}/return/condition${role === 'borrower' ? '/borrower' : ''}`,
    { condition, note }, { headers: bearer(token) })).data
}

export async function getBorrowHandoverQr(token: string, id: string) {
  return (await api.get<{ token: string; expiresAt: string }>(`/${encodeURIComponent(id)}/handover/qr`, { headers: bearer(token) })).data
}

export async function redeemBorrowHandoverQr(token: string, id: string, qrToken: string) {
  return (await api.post<BorrowRequest>(`/${encodeURIComponent(id)}/handover/qr/redeem`,
    { token: qrToken }, { headers: bearer(token) })).data
}

export async function getBorrowReturnQr(token: string, id: string) {
  return (await api.get<{ token: string; expiresAt: string }>(`/${encodeURIComponent(id)}/return/qr`, { headers: bearer(token) })).data
}

export async function redeemBorrowReturnQr(token: string, id: string, qrToken: string) {
  return (await api.post<BorrowRequest>(`/${encodeURIComponent(id)}/return/qr/redeem`,
    { token: qrToken }, { headers: bearer(token) })).data
}
