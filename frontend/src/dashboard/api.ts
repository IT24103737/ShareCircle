import axios from 'axios'

export interface MemberDashboard {
  activeListings: number
  archivedListings: number
  incomingBorrowing: number
  incomingDonations: number
  incomingExchanges: number
  outgoingRequests: number
  completedHandovers: number
  unreadMessages: number
}

export interface AdminDashboard {
  registeredAccounts: number
  verifiedActiveAccounts: number
  availableListings: number
  archivedListings: number
  completedLoans: number
  completedDonations: number
  completedExchanges: number
  publishedReviews: number
}

export async function getAdminDashboard(token: string) {
  return (await axios.get<AdminDashboard>('/api/dashboard/admin', {
    headers: { Authorization: `Bearer ${token}` }, timeout: 15000,
  })).data
}

export async function getMemberDashboard(token: string) {
  return (await axios.get<MemberDashboard>('/api/dashboard', {
    headers: { Authorization: `Bearer ${token}` }, timeout: 15000,
  })).data
}
