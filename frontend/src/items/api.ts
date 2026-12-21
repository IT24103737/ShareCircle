import axios from 'axios'

export interface Category {
  id: string
  name: string
  description: string
}

export type ListingType = 'Borrow' | 'Donate' | 'Exchange'
export type ItemCondition = 'New' | 'LikeNew' | 'Good' | 'Fair' | 'Poor'
export type ListingStatus = 'Available' | 'Unavailable' | 'Archived'

export interface Listing {
  id: string
  ownerId: string
  categoryId: string
  categoryName: string
  title: string
  description: string
  condition: ItemCondition
  listingType: ListingType
  status: ListingStatus
  city: string
  createdAt: string
  updatedAt: string
  hasPhoto: boolean
  canRestore?: boolean
  isModerated?: boolean
  isOnLoan?: boolean
}

export interface ListingPage {
  items: Listing[]
  page: number
  pageSize: number
  totalCount: number
}

export interface ListingHistory {
  currentCondition: ItemCondition
  events: { type: 'Listed' | 'Borrowed' | 'Returned' | 'Owner condition report' | 'Borrower condition report'; occurredAt: string; condition?: ItemCondition | null; note?: string | null }[]
}

export interface ListingInput {
  categoryId: string
  title: string
  description: string
  condition: ItemCondition
  listingType: ListingType
  city: string
  isAvailable: boolean
}

const api = axios.create({ baseURL: '/api', timeout: 15000 })

function bearer(token: string) {
  return { Authorization: `Bearer ${token}` }
}

export async function getCategories() {
  return (await api.get<Category[]>('/categories')).data
}

export async function getListings(query: URLSearchParams) {
  return (await api.get<ListingPage>(`/listings?${query.toString()}`)).data
}

export async function getListing(id: string) {
  return (await api.get<Listing>(`/listings/${encodeURIComponent(id)}`)).data
}

export async function getListingHistory(id: string) {
  return (await api.get<ListingHistory>(`/listings/${encodeURIComponent(id)}/history`)).data
}

export async function getMyListings(token: string, page: number, pageSize = 20) {
  return (await api.get<ListingPage>('/listings/mine', {
    headers: bearer(token), params: { page, pageSize },
  })).data
}

export async function createListing(token: string, input: ListingInput) {
  return (await api.post<Listing>('/listings', input, { headers: bearer(token) })).data
}

export async function updateListing(token: string, id: string, input: ListingInput) {
  return (await api.put<Listing>(`/listings/${encodeURIComponent(id)}`, input, { headers: bearer(token) })).data
}

export async function archiveListing(token: string, id: string) {
  await api.delete(`/listings/${encodeURIComponent(id)}`, { headers: bearer(token) })
}

export async function restoreListing(token: string, id: string) {
  await api.post(`/listings/${encodeURIComponent(id)}/restore`, undefined, { headers: bearer(token) })
}

export async function getWishlist(token: string, page: number) {
  return (await api.get<ListingPage>('/wishlist', { headers: bearer(token), params: { page } })).data
}

export async function isWishlisted(token: string, id: string) {
  return (await api.get<{ isSaved: boolean }>(`/wishlist/${encodeURIComponent(id)}`, { headers: bearer(token) })).data.isSaved
}

export async function saveToWishlist(token: string, id: string) {
  await api.put(`/wishlist/${encodeURIComponent(id)}`, undefined, { headers: bearer(token) })
}

export async function removeFromWishlist(token: string, id: string) {
  await api.delete(`/wishlist/${encodeURIComponent(id)}`, { headers: bearer(token) })
}

export function listingPhotoUrl(listing: Listing) {
  return `/api/listings/${encodeURIComponent(listing.id)}/photo?v=${encodeURIComponent(listing.updatedAt)}`
}

export async function uploadListingPhoto(token: string, id: string, photo: Blob) {
  const body = new FormData()
  body.append('photo', photo, 'listing.png')
  await api.put(`/listings/${encodeURIComponent(id)}/photo`, body, { headers: bearer(token) })
}

export async function removeListingPhoto(token: string, id: string) {
  await api.delete(`/listings/${encodeURIComponent(id)}/photo`, { headers: bearer(token) })
}
