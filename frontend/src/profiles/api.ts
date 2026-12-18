import axios from 'axios'

export interface PublicProfile {
  userId: string
  displayName: string
  bio: string | null
  city: string | null
  memberSince: string
  publicListingCount: number
  completedHandovers: number
  reviewCount: number
  trustScore: number | null
}

export interface PublicProfileInput {
  displayName: string
  bio: string
  city: string
}

export interface MemberReview { id: string; reviewerId: string; reviewerName: string; reviewedUserId: string; transactionType: string; transactionId: string; rating: number; comment: string | null; createdAt: string }
export interface ReviewPage { items: MemberReview[]; page: number; pageSize: number; totalCount: number; averageRating: number | null }
export interface ReviewOpportunity { transactionType: string; transactionId: string; reviewedUserId: string; memberName: string; itemTitle: string }

const api = axios.create({ baseURL: '/api', timeout: 15000 })

export async function getMemberReviews(id: string) {
  return (await api.get<ReviewPage>(`/reviews/members/${encodeURIComponent(id)}`)).data
}

export async function getReviewOpportunities(token: string) {
  return (await api.get<ReviewOpportunity[]>('/reviews/opportunities', { headers: { Authorization: `Bearer ${token}` } })).data
}

export async function createMemberReview(token: string, input: { transactionType: string; transactionId: string; rating: number; comment: string }) {
  return (await api.post<MemberReview>('/reviews', input, { headers: { Authorization: `Bearer ${token}` } })).data
}

export async function getPublicProfile(id: string) {
  return (await api.get<PublicProfile>(`/users/${encodeURIComponent(id)}/profile`)).data
}

export async function getMyPublicProfile(token: string) {
  return (await api.get<PublicProfile>('/users/me/public-profile', {
    headers: { Authorization: `Bearer ${token}` },
  })).data
}

export async function updateMyPublicProfile(token: string, input: PublicProfileInput) {
  return (await api.put<PublicProfile>('/users/me/public-profile', input, {
    headers: { Authorization: `Bearer ${token}` },
  })).data
}
