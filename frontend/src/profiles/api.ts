import axios from 'axios'

export interface PublicProfile {
  userId: string
  displayName: string
  bio: string | null
  city: string | null
  memberSince: string
  publicListingCount: number
}

export interface PublicProfileInput {
  displayName: string
  bio: string
  city: string
}

const api = axios.create({ baseURL: '/api', timeout: 15000 })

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
