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

export async function getMemberDashboard(token: string) {
  return (await axios.get<MemberDashboard>('/api/dashboard', {
    headers: { Authorization: `Bearer ${token}` }, timeout: 15000,
  })).data
}
