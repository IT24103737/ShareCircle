import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { AxiosError } from 'axios'
import { StrictMode } from 'react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import App from './App'
import * as api from './auth/api'
import * as itemsApi from './items/api'
import * as photo from './items/photo'
import * as profilesApi from './profiles/api'
import * as borrowingApi from './borrowing/api'
import * as donationsApi from './donations/api'
import * as exchangesApi from './exchanges/api'
import * as notificationsApi from './notifications/api'
import * as messagesApi from './messages/api'
import * as dashboardApi from './dashboard/api'
import * as communityApi from './community/api'

vi.mock('./auth/api', async (importOriginal) => ({
  ...await importOriginal<typeof api>(),
  startBrowserSession: vi.fn(),
  refreshBrowserSession: vi.fn(),
  endBrowserSession: vi.fn(),
  fetchProfile: vi.fn(),
  verifyAdminAccess: vi.fn(),
  registerAccount: vi.fn(),
  resumeOnboarding: vi.fn(),
  sendVerificationCode: vi.fn(),
  verifyCode: vi.fn(),
  requestPasswordReset: vi.fn(),
  resetPassword: vi.fn(),
}))

vi.mock('./items/api', () => ({
  getCategories: vi.fn(),
  getListings: vi.fn(),
  getListing: vi.fn(),
  getListingHistory: vi.fn(),
  getMyListings: vi.fn(),
  createListing: vi.fn(),
  updateListing: vi.fn(),
  archiveListing: vi.fn(),
  restoreListing: vi.fn(),
  getWishlist: vi.fn(),
  isWishlisted: vi.fn(),
  saveToWishlist: vi.fn(),
  removeFromWishlist: vi.fn(),
  uploadListingPhoto: vi.fn(),
  removeListingPhoto: vi.fn(),
  listingPhotoUrl: (item: itemsApi.Listing) => `/api/listings/${item.id}/photo`,
}))

vi.mock('./items/photo', () => ({ prepareListingPhoto: vi.fn() }))
vi.mock('./dashboard/api', () => ({ getMemberDashboard: vi.fn(), getAdminDashboard: vi.fn(), getAdminStatistic: vi.fn() }))

vi.mock('./profiles/api', () => ({
  getPublicProfile: vi.fn(),
  getMyPublicProfile: vi.fn(),
  updateMyPublicProfile: vi.fn(),
  getMemberReviews: vi.fn(),
  getReviewOpportunities: vi.fn(),
  createMemberReview: vi.fn(),
}))

vi.mock('./borrowing/api', () => ({
  createBorrowRequest: vi.fn(),
  getBorrowRequests: vi.fn(),
  getBorrowRequestPhoto: vi.fn(),
  changeBorrowRequest: vi.fn(),
  recordReturnCondition: vi.fn(),
  getBorrowHandoverQr: vi.fn(),
  redeemBorrowHandoverQr: vi.fn(),
  getBorrowReturnQr: vi.fn(),
  redeemBorrowReturnQr: vi.fn(),
}))

vi.mock('./donations/api', () => ({
  createDonationRequest: vi.fn(),
  getDonationRequests: vi.fn(),
  changeDonationRequest: vi.fn(),
}))

vi.mock('./exchanges/api', () => ({
  getMyExchangeOffers: vi.fn(),
  createExchangeRequest: vi.fn(),
  getExchangeRequests: vi.fn(),
  changeExchangeRequest: vi.fn(),
}))

vi.mock('./notifications/api', () => ({
  getNotifications: vi.fn(),
  markNotificationsSeen: vi.fn(),
  markCategoryRead: vi.fn(),
}))

vi.mock('./messages/api', () => ({
  startMessageThread: vi.fn(),
  getMessageThreads: vi.fn(),
  getMessageThread: vi.fn(),
  sendDirectMessage: vi.fn(),
}))

vi.mock('./community/api', () => ({
  getCommunityRequests: vi.fn(), getMyCommunityRequests: vi.fn(),
  createCommunityRequest: vi.fn(), setCommunityRequestClosed: vi.fn(), offerCommunityItem: vi.fn(),
  getMyCommunityOffers: vi.fn(), withdrawCommunityOffer: vi.fn(),
}))

const email = 'member@example.test'
const password = 'Example@123'
const profile = { userId: 'member', email, firstName: 'Sam', lastName: 'N', roles: ['User'] }
const category = { id: 'cat-1', name: 'Tools & DIY', description: 'Tools to share' }
const listing: itemsApi.Listing = {
  id: 'item-1', ownerId: 'member', categoryId: category.id, categoryName: category.name,
  title: 'Cordless drill', description: 'A reliable drill for home projects.',
  condition: 'Good', listingType: 'Borrow', status: 'Available', city: 'Colombo',
  createdAt: expiresLater(), updatedAt: expiresLater(),
  hasPhoto: false,
}
const publicProfile: profilesApi.PublicProfile = {
  userId: 'neighbor', displayName: 'Community Maker', bio: 'I share tools.',
  city: 'Colombo', memberSince: '2026-12-01T00:00:00Z', publicListingCount: 1,
  completedHandovers: 1, reviewCount: 1, trustScore: 64,
}
const borrowRequest: borrowingApi.BorrowRequest = {
  id: 'request-1', listingId: 'item-1', listingTitle: 'Cordless drill',
  ownerId: 'member', borrowerId: 'neighbor', startDate: '2027-01-10',
  endDate: '2027-01-12', status: 'Pending', createdAt: expiresLater(), updatedAt: expiresLater(),
  transactionStatus: null, ownerHandoverConfirmed: false, borrowerReceiptConfirmed: false, returnConditionReported: false, borrowerReturnConditionReported: false,
}
const donationRequest: donationsApi.DonationRequest = {
  id: 'donation-1', listingId: 'item-1', listingTitle: 'Cordless drill',
  ownerId: 'member', recipientId: 'neighbor', status: 'Pending',
  ownerHandoverConfirmed: false, createdAt: expiresLater(), updatedAt: expiresLater(),
}
const exchangeRequest: exchangesApi.ExchangeRequest = {
  id: 'exchange-1', requestedListingId: 'item-1', requestedListingTitle: 'Cordless drill',
  requestedOwnerId: 'neighbor', offeredListingId: 'item-2', offeredListingTitle: 'Garden rake',
  requesterId: 'member', status: 'Pending', requesterConfirmed: false, ownerConfirmed: false,
  createdAt: expiresLater(), updatedAt: expiresLater(),
}
const messageThread: messagesApi.MessageThreadSummary = {
  id: 'thread-1', listingId: 'item-1', listingTitle: 'Cordless drill',
  otherMemberId: 'neighbor', otherMemberName: 'Community Maker',
  updatedAt: expiresLater(), lastMessagePreview: null,
}

function expiresLater() {
  return new Date(Date.now() + 10 * 60000).toISOString()
}

function httpError(status: number, data = {}) {
  return Object.assign(new AxiosError(), { response: { status, data, headers: {} } })
}

function CurrentLocation() {
  const { pathname, search, hash } = useLocation()
  return <output data-testid="route">{pathname}{search}{hash}</output>
}

function open(entry: string | { pathname: string; state: unknown } = '/') {
  const user = userEvent.setup()
  render(<MemoryRouter initialEntries={[entry]}><App /><CurrentLocation /></MemoryRouter>)
  return user
}

async function fillLogin(user: ReturnType<typeof userEvent.setup>) {
  await user.type(await screen.findByLabelText('Email address'), email)
  await user.type(screen.getByLabelText('Password', { exact: true }), password)
  await user.click(screen.getByRole('button', { name: 'Log in' }))
}

beforeEach(() => {
  vi.resetAllMocks()
  vi.mocked(api.refreshBrowserSession).mockRejectedValue(httpError(401))
  vi.mocked(api.fetchProfile).mockResolvedValue(profile)
  vi.mocked(api.startBrowserSession).mockResolvedValue({ accessToken: 'memory-only', accessTokenExpiresAt: expiresLater() })
  vi.mocked(itemsApi.getCategories).mockResolvedValue([category])
  vi.mocked(communityApi.getCommunityRequests).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(communityApi.getMyCommunityRequests).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(communityApi.getMyCommunityOffers).mockResolvedValue([])
  vi.mocked(itemsApi.getListings).mockResolvedValue({ items: [listing], page: 1, pageSize: 20, totalCount: 1 })
  vi.mocked(itemsApi.getListing).mockResolvedValue(listing)
  vi.mocked(itemsApi.getListingHistory).mockResolvedValue({ currentCondition: 'Good', events: [{ type: 'Listed', occurredAt: listing.createdAt }] })
  vi.mocked(itemsApi.getMyListings).mockResolvedValue({ items: [listing], page: 1, pageSize: 20, totalCount: 1 })
  vi.mocked(itemsApi.createListing).mockResolvedValue(listing)
  vi.mocked(itemsApi.getWishlist).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(itemsApi.isWishlisted).mockResolvedValue(false)
  vi.mocked(photo.prepareListingPhoto).mockResolvedValue(new Blob(['png'], { type: 'image/png' }))
  vi.mocked(profilesApi.getPublicProfile).mockResolvedValue(publicProfile)
  vi.mocked(dashboardApi.getMemberDashboard).mockResolvedValue({ activeListings: 2, archivedListings: 1,
    incomingBorrowing: 3, incomingDonations: 0, incomingExchanges: 1, outgoingRequests: 2,
    completedHandovers: 4, unreadMessages: 1, completedBorrowing: 2,
    completedDonations: 1, completedExchanges: 1 })
  vi.mocked(profilesApi.getMemberReviews).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, averageRating: null })
  vi.mocked(profilesApi.getReviewOpportunities).mockResolvedValue([])
  vi.mocked(profilesApi.getMyPublicProfile).mockResolvedValue({ ...publicProfile, userId: 'member', displayName: 'ShareCircle member', bio: null, city: null })
  vi.mocked(profilesApi.updateMyPublicProfile).mockResolvedValue({ ...publicProfile, userId: 'member' })
  vi.mocked(borrowingApi.getBorrowRequests).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(borrowingApi.getBorrowRequestPhoto).mockResolvedValue(null)
  vi.mocked(borrowingApi.createBorrowRequest).mockResolvedValue(borrowRequest)
  vi.mocked(donationsApi.getDonationRequests).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(donationsApi.createDonationRequest).mockResolvedValue(donationRequest)
  vi.mocked(exchangesApi.getMyExchangeOffers).mockResolvedValue([])
  vi.mocked(exchangesApi.getExchangeRequests).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(exchangesApi.createExchangeRequest).mockResolvedValue(exchangeRequest)
  vi.mocked(notificationsApi.getNotifications).mockResolvedValue({
    borrowingUnread: 0, donationsUnread: 0, exchangesUnread: 0, messagesUnread: 0, items: [],
  })
  vi.mocked(notificationsApi.markNotificationsSeen).mockResolvedValue(undefined)
  vi.mocked(notificationsApi.markCategoryRead).mockResolvedValue(undefined)
  vi.mocked(messagesApi.startMessageThread).mockResolvedValue(messageThread)
  vi.mocked(messagesApi.getMessageThreads).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
  vi.mocked(messagesApi.getMessageThread).mockResolvedValue({
    thread: messageThread, items: [], page: 1, pageSize: 50, totalCount: 0,
  })
})

describe('ShareCircle browser authentication', () => {
  it('keeps registration closed in the private production demo', async () => {
    vi.stubEnv('PROD', true)
    try {
      const user = open('/')
      const demoLink = await screen.findByRole('link', { name: 'Log in to demo' })
      expect(demoLink).toHaveAttribute('href', '/login')
      expect(screen.queryByRole('link', { name: 'Join ShareCircle' })).not.toBeInTheDocument()

      await user.click(demoLink)
      expect(await screen.findByRole('heading', { name: 'Welcome back' })).toBeInTheDocument()
      expect(screen.queryByRole('link', { name: 'Create an account' })).not.toBeInTheDocument()
    } finally {
      vi.unstubAllEnvs()
    }
  })

  it('marks the current section in the shared navigation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const user = open('/community-requests')
    expect(await screen.findByRole('link', { name: 'Community needs' })).toHaveAttribute('aria-current', 'page')

    await user.click(await screen.findByRole('link', { name: 'My listings' }))
    expect(await screen.findByRole('link', { name: 'My listings' })).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('link', { name: 'Browse' })).not.toHaveAttribute('aria-current')

    await user.click(screen.getByRole('link', { name: 'Requests' }))
    expect(await screen.findByRole('link', { name: 'Requests' })).toHaveAttribute('aria-current', 'page')
  })

  it('lets visitors browse community needs and offers sign in to post', async () => {
    open('/community-requests')
    expect(await screen.findByText('No open requests match these filters.')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Log in to post an item request' })).toHaveAttribute('href', '/login')
  })

  it('retries community requests after a failed read', async () => {
    vi.mocked(communityApi.getCommunityRequests).mockRejectedValueOnce(new Error('Network unavailable'))
    const user = open('/community-requests')
    expect(await screen.findByText('Community requests could not be loaded.')).toBeInTheDocument()
    expect(screen.queryByText('Loading community requests…')).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Try loading again' }))
    expect(await screen.findByText('No open requests match these filters.')).toBeInTheDocument()
  })

  it('separates community requests, personal activity, and the new request form', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    open('/community-requests')
    expect(await screen.findByRole('region', { name: 'Open requests' })).toBeInTheDocument()
    expect(await screen.findByRole('region', { name: 'Your open offers' })).toBeInTheDocument()
    expect(screen.getByRole('region', { name: 'Your requests' })).toBeInTheDocument()
    const ask = screen.getByRole('region', { name: 'Ask your community' })
    expect(within(ask).getByRole('button', { name: 'Post request' })).toBeInTheDocument()
  })

  it('lets a member offer their listing through a private conversation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(communityApi.getCommunityRequests).mockResolvedValue({
      items: [{ id: 'need-1', requesterId: 'neighbor', requesterName: 'Neighbor',
        categoryId: category.id, categoryName: category.name, title: 'Sewing machine',
        description: 'Needed for a community project.', city: 'Colombo', isClosed: false,
        createdAt: expiresLater(), updatedAt: expiresLater() }], page: 1, pageSize: 20, totalCount: 1,
    })
    vi.mocked(communityApi.offerCommunityItem).mockResolvedValue({ threadId: 'thread-1' })
    const user = open('/community-requests')
    await user.click(await screen.findByRole('button', { name: 'Offer an item' }))
    await user.selectOptions(screen.getByLabelText('Your listed item'), 'item-1')
    await user.type(screen.getByLabelText('Message to requester'), 'You can use my item.')
    await user.click(screen.getByRole('button', { name: 'Send offer' }))
    await waitFor(() => expect(communityApi.offerCommunityItem).toHaveBeenCalledWith(
      'restored', 'need-1', 'item-1', 'You can use my item.'))
    await waitFor(() => expect(screen.getByTestId('route')).toHaveTextContent('/messages/thread-1'))
  })

  it('excludes an already offered item until the member withdraws its offer', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(communityApi.getCommunityRequests).mockResolvedValue({
      items: [{ id: 'need-2', requesterId: 'neighbor', requesterName: 'Neighbor',
        categoryId: category.id, categoryName: category.name, title: 'Toy car',
        description: 'Needed for a child to play.', city: 'Colombo', isClosed: false,
        createdAt: expiresLater(), updatedAt: expiresLater() }], page: 1, pageSize: 20, totalCount: 1,
    })
    vi.mocked(communityApi.getMyCommunityOffers)
      .mockResolvedValueOnce([{ id: 'offer-1', requestId: 'need-1', requestTitle: 'Office chair',
        listingId: 'item-1', listingTitle: 'Cordless drill', threadId: 'thread-1', createdAt: expiresLater() }])
      .mockResolvedValue([])
    const user = open('/community-requests')
    await user.click(await screen.findByRole('button', { name: 'Offer an item' }))
    expect(screen.queryByRole('option', { name: 'Cordless drill' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Withdraw offer' }))
    await waitFor(() => expect(communityApi.withdrawCommunityOffer).toHaveBeenCalledWith('restored', 'offer-1'))
    expect(await screen.findByRole('option', { name: 'Cordless drill' })).toBeInTheDocument()
  })

  it('returns to a community need after listing an item to offer', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(communityApi.getCommunityRequests).mockResolvedValue({
      items: [{ id: 'need-1', requesterId: 'neighbor', requesterName: 'Neighbor',
        categoryId: category.id, categoryName: category.name, title: 'Sewing machine',
        description: 'Needed for a community project.', city: 'Colombo', isClosed: false,
        createdAt: expiresLater(), updatedAt: expiresLater() }], page: 1, pageSize: 20, totalCount: 1,
    })
    const user = open('/community-requests')
    await user.click(await screen.findByRole('button', { name: 'Offer an item' }))
    await user.click(screen.getByRole('link', { name: /Item not listed yet/ }))
    expect(await screen.findByRole('heading', { name: 'List an item' })).toBeInTheDocument()
    await user.type(screen.getByLabelText('Title'), 'Sewing machine')
    await user.type(screen.getByLabelText('Description'), 'A machine available for community use.')
    await user.selectOptions(screen.getByLabelText('Category'), category.id)
    await user.type(screen.getByLabelText('City'), 'Colombo')
    await user.click(screen.getByRole('button', { name: /Create listing/ }))
    await waitFor(() => expect(screen.getByTestId('route')).toHaveTextContent('/community-requests?'))
    expect(screen.getByTestId('route')).toHaveTextContent('offerRequestId=need-1')
    expect(screen.getByTestId('route')).toHaveTextContent('listingId=item-1')
    expect(await screen.findByRole('combobox', { name: 'Your listed item' })).toHaveValue('item-1')
  })

  it('keeps the home page public', () => {
    open()
    expect(screen.getByRole('heading', { name: /share more.*waste less/i })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'One community. More ways to share.' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Explore community needs' })).toHaveAttribute('href', '/community-requests')
    expect(screen.getByRole('link', { name: 'Browse exchanges' })).toHaveAttribute('href', '/listings?listingType=Exchange')
    expect(screen.getByRole('link', { name: 'Browse donations' })).toHaveAttribute('href', '/listings?listingType=Donate')
    expect(screen.getByRole('img', { name: 'Neighbors exchanging a projector and cookbooks' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Get started' })).toHaveAttribute('href', '/register')
    expect(screen.getByRole('link', { name: 'Log in' })).toHaveAttribute('href', '/login')
    expect(screen.getByRole('link', { name: 'About us' })).toHaveAttribute('href', '/about')
    expect(screen.getByRole('link', { name: 'Contact us' })).toHaveAttribute('href', '/contact')
  })

  it('reveals the feature tour as sections enter the viewport', () => {
    const observed: Element[] = []
    let reveal: IntersectionObserverCallback | undefined
    vi.stubGlobal('matchMedia', () => ({ matches: false }))
    vi.stubGlobal('IntersectionObserver', class {
      constructor(callback: IntersectionObserverCallback) { reveal = callback }
      observe(element: Element) { observed.push(element) }
      unobserve() { /* Already revealed. */ }
      disconnect() { /* Cleanup. */ }
    })
    try {
      open()
      const intro = screen.getByRole('heading', { name: 'One community. More ways to share.' }).parentElement!
      const exchangePanel = screen.getByRole('heading', { name: 'Trade what you have for what you need' }).closest('article')!
      expect(observed).toHaveLength(7)
      expect(intro).not.toHaveClass('is-visible')
      reveal?.([{ target: intro, isIntersecting: true } as unknown as IntersectionObserverEntry], {} as IntersectionObserver)
      reveal?.([{ target: exchangePanel, isIntersecting: true } as unknown as IntersectionObserverEntry], {} as IntersectionObserver)
      expect(intro).toHaveClass('is-visible')
      expect(exchangePanel).toHaveClass('is-visible')
      reveal?.([{ target: exchangePanel, isIntersecting: false } as unknown as IntersectionObserverEntry], {} as IntersectionObserver)
      expect(exchangePanel).not.toHaveClass('is-visible')
      reveal?.([{ target: exchangePanel, isIntersecting: true } as unknown as IntersectionObserverEntry], {} as IntersectionObserver)
      expect(exchangePanel).toHaveClass('is-visible')
    } finally { vi.unstubAllGlobals() }
  })

  it('shows public About and Contact pages', async () => {
    const user = open('/about')
    expect(screen.getByRole('heading', { name: 'Useful things deserve to be shared.' })).toBeInTheDocument()
    await user.click(screen.getByRole('link', { name: 'Contact us' }))
    expect(screen.getByRole('heading', { name: 'We would like to hear from you.' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'sharecircle.official@gmail.com' })).toHaveAttribute('href', 'mailto:sharecircle.official@gmail.com')
    expect(screen.getByRole('link', { name: 'Report a technical issue' })).toHaveAttribute('href', 'https://mail.google.com/mail/?view=cm&fs=1&to=sharecircle.official%40gmail.com&su=ShareCircle%20technical%20issue')
  })

  it('groups personal destinations under the profile menu', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const user = open('/listings')
    const menu = await screen.findByRole('button', { name: 'Profile menu' })
    expect(screen.queryByRole('link', { name: 'Messages' })).not.toBeInTheDocument()
    await user.click(menu)
    expect(menu).toHaveAttribute('aria-expanded', 'true')
    expect(screen.getByRole('link', { name: 'Donations' })).toHaveAttribute('href', '/donations')
    expect(screen.getByRole('link', { name: 'Messages' })).toHaveAttribute('href', '/messages')
    expect(screen.getByRole('link', { name: 'Wishlist' })).toHaveAttribute('href', '/wishlist')
    await user.click(document.getElementById('profile-menu-panel')!)
    expect(menu).toHaveAttribute('aria-expanded', 'true')
    await user.click(screen.getByRole('heading', { name: /Find something to share/i }))
    expect(menu).toHaveAttribute('aria-expanded', 'false')
    await user.click(menu)
    await user.keyboard('{Escape}')
    expect(screen.queryByRole('link', { name: 'Messages' })).not.toBeInTheDocument()
  })

  it('redirects anonymous visitors and returns them to the intended page after login', async () => {
    const user = open('/dashboard?intent=offer#draft')
    await fillLogin(user)

    expect(await screen.findByRole('heading', { name: 'Welcome, Sam' })).toBeInTheDocument()
    expect(screen.getByTestId('route')).toHaveTextContent('/dashboard?intent=offer#draft')
    expect(api.fetchProfile).toHaveBeenCalledWith('memory-only')
    expect(localStorage.length).toBe(0)
    expect(sessionStorage.length).toBe(0)
  })

  it('ignores a return destination outside the app', async () => {
    const user = open({ pathname: '/login', state: { from: '//outside.example/dashboard' } })
    await fillLogin(user)

    await screen.findByRole('heading', { name: 'Welcome, Sam' })
    expect(screen.getByTestId('route')).toHaveTextContent('/dashboard')
  })

  it('restores a browser session on entry and logs out through the API', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const user = open('/dashboard')

    await user.click(await screen.findByRole('button', { name: 'Log out' }))

    expect(await screen.findByText('You’ve been logged out.')).toBeInTheDocument()
    expect(api.fetchProfile).toHaveBeenCalledWith('restored')
    expect(api.endBrowserSession).toHaveBeenCalledOnce()
    expect(screen.queryByText(email)).not.toBeInTheDocument()
  })

  it('shows the signed-in member activity summary', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    open('/dashboard')
    await screen.findByRole('heading', { name: 'Welcome, Sam' })
    const header = screen.getByRole('banner')
    expect(within(header).getByRole('navigation', { name: 'Main navigation' })).toBeInTheDocument()
    expect(within(header).getByRole('link', { name: 'Browse' })).toHaveAttribute('href', '/listings')
    expect(header.nextElementSibling).toContainElement(screen.getByRole('button', { name: 'Log out' }))
    expect(await screen.findByText('Active listings')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: '2 Active listings' })).toHaveAttribute('href', '/listings/mine')
    expect(screen.getByRole('link', { name: '1 Unread messages' })).toHaveAttribute('href', '/messages')
    expect(screen.getByRole('heading', { name: 'Your sharing impact' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: '2 Completed borrows' })).toHaveAttribute('href', '/borrowing')
    expect(screen.getByRole('link', { name: '1 Completed donations' })).toHaveAttribute('href', '/donations')
    expect(screen.getByRole('link', { name: '1 Completed exchanges' })).toHaveAttribute('href', '/exchanges')
    expect(screen.getByRole('link', { name: 'List an item' })).toHaveAttribute('href', '/listings/new')
    expect(screen.queryByRole('link', { name: 'Manage my listings' })).not.toBeInTheDocument()
    expect(dashboardApi.getMemberDashboard).toHaveBeenCalledWith('restored')
  })

  it('redeems a borrowing handover scan and removes the token from the URL', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(borrowingApi.redeemBorrowHandoverQr).mockResolvedValue({ ...borrowRequest, transactionStatus: 'Active' })
    const user = open('/borrowing/scan#id=request-1&token=handover-code')
    await user.click(await screen.findByRole('button', { name: 'Confirm receipt' }))
    expect(await screen.findByText('Receipt confirmed. Your borrowing request is now active.')).toBeInTheDocument()
    expect(borrowingApi.redeemBorrowHandoverQr).toHaveBeenCalledWith('restored', 'request-1', 'handover-code')
    expect(screen.getByTestId('route')).toHaveTextContent('/borrowing/scan')
    expect(screen.getByTestId('route')).not.toHaveTextContent('handover-code')
  })

  it('keeps a handover code through login in development Strict Mode', async () => {
    vi.mocked(borrowingApi.redeemBorrowHandoverQr).mockResolvedValue({ ...borrowRequest, transactionStatus: 'Active' })
    const user = userEvent.setup()
    render(<StrictMode><MemoryRouter initialEntries={['/borrowing/scan#id=request-1&token=handover-code']}><App /><CurrentLocation /></MemoryRouter></StrictMode>)
    await fillLogin(user)
    expect(await screen.findByText('Check that you have received the item, then confirm receipt below.')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Confirm receipt' }))
    expect(await screen.findByText('Receipt confirmed. Your borrowing request is now active.')).toBeInTheDocument()
    expect(borrowingApi.redeemBorrowHandoverQr).toHaveBeenCalledTimes(1)
  })

  it('requires the owner to confirm a borrowing return from the QR link', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(borrowingApi.redeemBorrowReturnQr).mockResolvedValue({ ...borrowRequest, status: 'Completed', transactionStatus: 'Completed' })
    const user = open('/borrowing/return/scan#id=request-1&token=return-code')
    await user.click(await screen.findByRole('button', { name: 'Confirm return' }))
    expect(await screen.findByText('Return confirmed. This borrowing is complete.')).toBeInTheDocument()
    expect(borrowingApi.redeemBorrowReturnQr).toHaveBeenCalledWith('restored', 'request-1', 'return-code')
    expect(screen.getByTestId('route')).not.toHaveTextContent('return-code')
  })

  it('registers, verifies email then phone, and returns to login', async () => {
    vi.mocked(api.registerAccount).mockResolvedValue({
      email, emailVerificationRequired: true, phoneVerificationRequired: true,
      onboardingToken: 'onboarding', onboardingExpiresAt: expiresLater(), message: 'Verify your account.',
    })
    vi.mocked(api.sendVerificationCode)
      .mockResolvedValueOnce({ challengeId: 'email-challenge', expiresAt: expiresLater(), accountVerified: false, message: '' })
      .mockResolvedValueOnce({ challengeId: 'phone-challenge', expiresAt: expiresLater(), accountVerified: false, message: '' })
    vi.mocked(api.verifyCode)
      .mockResolvedValueOnce({ accountVerified: false, message: '' })
      .mockResolvedValueOnce({ accountVerified: true, message: '' })

    const user = open('/register')
    await user.type(await screen.findByLabelText('First name'), 'Sam')
    await user.type(screen.getByLabelText('Last name'), 'N')
    await user.type(screen.getByLabelText('Email address'), email)
    await user.type(screen.getByLabelText('Phone number'), '+94 77 123 4567')
    await user.type(screen.getByLabelText('Password', { exact: true }), password)
    await user.type(screen.getByLabelText('Confirm password'), password)
    await user.click(screen.getByRole('button', { name: 'Create account' }))

    for (const step of ['email', 'phone']) {
      expect(await screen.findByRole('heading', { name: `Verify your ${step}` })).toBeInTheDocument()
      await user.click(screen.getByRole('button', { name: 'Send code' }))
      await user.type(await screen.findByLabelText('Verification code'), '123456')
      await user.click(screen.getByRole('button', { name: 'Verify code' }))
      expect(api.verifyCode).toHaveBeenCalledWith(step, 'onboarding', `${step}-challenge`, '123456')
    }

    expect(await screen.findByText('Your account is verified. You can now log in.')).toBeInTheDocument()
    expect(api.registerAccount).toHaveBeenCalledWith(expect.objectContaining({ phoneNumber: '+94771234567' }))
    expect(sessionStorage.length).toBe(0)
  })

  it('resumes the unfinished verification step after valid credentials', async () => {
    vi.mocked(api.startBrowserSession).mockRejectedValue(httpError(403, { phoneVerificationRequired: true }))
    vi.mocked(api.resumeOnboarding).mockResolvedValue({
      email, emailVerificationRequired: false, phoneVerificationRequired: true,
      onboardingToken: 'new-onboarding', onboardingExpiresAt: expiresLater(), message: '',
    })
    const user = open('/login')
    await fillLogin(user)

    expect(await screen.findByRole('heading', { name: 'Verify your phone' })).toBeInTheDocument()
    expect(api.resumeOnboarding).toHaveBeenCalledWith({ email, password })
  })

  it('requests an email code and submits it with a new password', async () => {
    const user = open('/forgot-password')
    await user.type(await screen.findByLabelText('Email address'), email)
    await user.click(screen.getByRole('button', { name: 'Send reset code' }))
    expect(await screen.findByLabelText('Reset code')).toBeInTheDocument()
    expect(api.requestPasswordReset).toHaveBeenCalledWith(email)

    await user.type(screen.getByLabelText('Reset code'), 'email-reset-code')
    await user.type(screen.getByLabelText('New password'), password)
    await user.type(screen.getByLabelText('Confirm password'), password)
    await user.click(screen.getByRole('button', { name: 'Reset password' }))

    expect(await screen.findByText('Password updated. Log in with your new password.')).toBeInTheDocument()
    expect(api.resetPassword).toHaveBeenCalledWith({ email, newPassword: password, confirmPassword: password, token: 'email-reset-code' })
    expect(screen.getByTestId('route')).toHaveTextContent('/login')
  })

  it('loads platform statistics for an administrator', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(api.fetchProfile).mockResolvedValue({ ...profile, roles: ['Admin'] })
    vi.mocked(dashboardApi.getAdminDashboard).mockResolvedValue({
      registeredAccounts: 32, verifiedActiveAccounts: 24, availableListings: 16,
      archivedListings: 4, completedLoans: 3, completedDonations: 6, completedExchanges: 2, publishedReviews: 11,
    })
    vi.mocked(dashboardApi.getAdminStatistic).mockResolvedValue({ items: [
      { id: 'member-1', title: 'Community Maker', detail: 'Active' },
    ], page: 1, totalCount: 1 })
    const user = open('/admin')

    expect(await screen.findByText('Registered accounts')).toBeInTheDocument()
    expect(screen.getByText('32')).toBeInTheDocument()
    expect(dashboardApi.getAdminDashboard).toHaveBeenCalledWith('restored')
    expect(screen.getByRole('link', { name: 'Registered accounts 32' })).toHaveAttribute('href', '/admin?category=registered-accounts')
    await user.click(screen.getByRole('link', { name: 'Registered accounts 32' }))
    expect(await screen.findByText('Community Maker')).toBeInTheDocument()
    expect(dashboardApi.getAdminStatistic).toHaveBeenCalledWith('restored', 'registered-accounts', 1)
  })

  it('does not load admin data for a regular user', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    open('/admin')

    expect(await screen.findByRole('heading', { name: 'Administrator access required' })).toBeInTheDocument()
    expect(dashboardApi.getAdminDashboard).not.toHaveBeenCalled()
  })
})

describe('item discovery and listing management', () => {
  it('opens and closes the compact marketplace navigation', async () => {
    const user = open('/listings')
    const toggle = screen.getByRole('button', { name: 'Open menu' })
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    await user.click(toggle)
    expect(screen.getByRole('button', { name: 'Close menu' })).toHaveAttribute('aria-expanded', 'true')
    const navigation = screen.getByRole('navigation', { name: 'Main navigation' })
    await user.click(navigation)
    expect(toggle).toHaveAttribute('aria-expanded', 'true')
    await user.click(screen.getByRole('heading', { name: /Find something to share/i }))
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    await user.click(toggle)
    within(navigation).getByRole('link', { name: 'Browse' }).focus()
    await user.keyboard('{Escape}')
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    await user.click(toggle)
    await user.click(screen.getByRole('button', { name: 'Close menu' }))
    expect(screen.getByRole('button', { name: 'Open menu' })).toHaveAttribute('aria-expanded', 'false')
    await user.click(toggle)
    await user.click(within(navigation).getByRole('link', { name: 'Community needs' }))
    expect(screen.getByTestId('route')).toHaveTextContent('/community-requests')
    expect(screen.getByRole('button', { name: 'Open menu' })).toHaveAttribute('aria-expanded', 'false')
  })

  it('lets visitors search public listings and read item details', async () => {
    const user = open('/listings')
    expect(await screen.findByRole('heading', { name: 'Cordless drill' })).toBeInTheDocument()
    await user.type(screen.getByLabelText('Search'), 'drill')
    await user.selectOptions(screen.getByLabelText('Category'), category.id)
    await user.click(screen.getByRole('button', { name: 'Apply filters' }))

    await waitFor(() => expect(vi.mocked(itemsApi.getListings).mock.lastCall?.[0].get('search')).toBe('drill'))
    expect(vi.mocked(itemsApi.getListings).mock.lastCall?.[0].get('categoryId')).toBe(category.id)
    await user.click(screen.getByRole('link', { name: 'Cordless drill' }))
    expect(await screen.findByText('A reliable drill for home projects.')).toBeInTheDocument()
    expect(api.startBrowserSession).not.toHaveBeenCalled()
  })

  it('returns a visitor to listing creation after login and sends the owner token', async () => {
    const user = open('/listings/new')
    await fillLogin(user)
    expect(await screen.findByRole('heading', { name: 'List an item' })).toBeInTheDocument()
    await user.type(await screen.findByLabelText('Title'), 'Cordless drill')
    await user.type(screen.getByLabelText('Description'), 'A reliable drill for home projects.')
    await user.selectOptions(screen.getByLabelText('Category'), category.id)
    await user.type(screen.getByLabelText('City'), 'Colombo')
    await user.click(screen.getByRole('button', { name: /Create listing/ }))

    await waitFor(() => expect(itemsApi.createListing).toHaveBeenCalledWith('memory-only', expect.objectContaining({
      categoryId: category.id, title: 'Cordless drill', city: 'Colombo', isAvailable: true,
    })))
    expect(await screen.findByRole('heading', { name: 'Cordless drill' })).toBeInTheDocument()
    expect(screen.getByTestId('route')).toHaveTextContent('/listings/item-1')
    expect(localStorage.length).toBe(0)
  })

  it('archives an owned listing after confirmation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getMyListings)
      .mockResolvedValueOnce({ items: [listing], page: 1, pageSize: 20, totalCount: 1 })
      .mockResolvedValueOnce({ items: [{ ...listing, status: 'Archived' }], page: 1, pageSize: 20, totalCount: 1 })
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = open('/listings/mine')
    await user.click(await screen.findByRole('button', { name: 'Archive Cordless drill' }))

    await waitFor(() => expect(itemsApi.archiveListing).toHaveBeenCalledWith('restored', 'item-1'))
    expect(await screen.findByText('Archived')).toBeInTheDocument()
    confirm.mockRestore()
  })

  it('relists an owner-archived item after confirmation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getMyListings)
      .mockResolvedValueOnce({ items: [{ ...listing, status: 'Archived' }], page: 1, pageSize: 20, totalCount: 1 })
      .mockResolvedValueOnce({ items: [listing], page: 1, pageSize: 20, totalCount: 1 })
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = open('/listings/mine')
    await user.click(await screen.findByRole('button', { name: 'Relist Cordless drill' }))
    await waitFor(() => expect(itemsApi.restoreListing).toHaveBeenCalledWith('restored', 'item-1'))
    expect(await screen.findByRole('button', { name: 'Archive Cordless drill' })).toBeInTheDocument()
    confirm.mockRestore()
  })

  it('does not offer relisting for an item transferred by donation or exchange', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getMyListings).mockResolvedValue({
      items: [{ ...listing, status: 'Archived', canRestore: false }], page: 1, pageSize: 20, totalCount: 1,
    })
    open('/listings/mine')
    expect(await screen.findByText('Transferred item · cannot relist')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Relist Cordless drill' })).not.toBeInTheDocument()
  })

  it('labels a borrowed owner listing as on loan while keeping its listing settings', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getMyListings).mockResolvedValue({
      items: [{ ...listing, status: 'Available', isOnLoan: true }], page: 1, pageSize: 20, totalCount: 1,
    })
    open('/listings/mine')
    expect(await screen.findByText('On loan')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Archive Cordless drill' })).toBeInTheDocument()
  })

  it('labels an on-loan listing in public discovery even with the Any filter', async () => {
    vi.mocked(itemsApi.getListings).mockResolvedValue({
      items: [{ ...listing, isOnLoan: true }], page: 1, pageSize: 20, totalCount: 1,
    })
    open('/listings')
    expect(await screen.findByText('On loan')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Cordless drill' })).toBeInTheDocument()
  })

  it('does not offer borrowing while another member has the item', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValue({ ...listing, ownerId: 'neighbor', isOnLoan: true })
    open('/listings/item-1')
    expect(await screen.findByText('Borrowing requests open again after the owner confirms its return.', { exact: false })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Send borrowing request' })).not.toBeInTheDocument()
  })

  it('saves another member’s item and opens the private wishlist', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const neighborItem = { ...listing, ownerId: 'neighbor' }
    vi.mocked(itemsApi.getListing).mockResolvedValue(neighborItem)
    vi.mocked(itemsApi.getWishlist).mockResolvedValue({ items: [neighborItem], page: 1, pageSize: 20, totalCount: 1 })
    const user = open('/listings/item-1')

    await user.click(await screen.findByRole('button', { name: 'Save to wishlist' }))
    expect(itemsApi.saveToWishlist).toHaveBeenCalledWith('restored', 'item-1')
    expect(await screen.findByRole('button', { name: 'Remove from wishlist' })).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Profile menu' }))
    await user.click(screen.getByRole('link', { name: 'Wishlist' }))
    expect(await screen.findByRole('heading', { name: 'My wishlist' })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Cordless drill' })).toBeInTheDocument()
    expect(itemsApi.getWishlist).toHaveBeenCalledWith('restored', 1)
  })

  it('adds a photo to an owned listing from the edit page', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValueOnce(listing).mockResolvedValueOnce({ ...listing, hasPhoto: true })
    const user = open('/listings/item-1/edit')

    const fileInput = await screen.findByLabelText('Choose photo') as HTMLInputElement
    await user.upload(fileInput, new File(['image'], 'drill.jpg', { type: 'image/jpeg' }))
    expect(fileInput.files).toHaveLength(1)
    expect(fileInput.files![0].size).toBeGreaterThan(0)
    await user.click(screen.getByRole('button', { name: 'Add photo' }))
    await waitFor(() => expect(photo.prepareListingPhoto).toHaveBeenCalledOnce())
    await waitFor(() => expect(itemsApi.uploadListingPhoto).toHaveBeenCalledWith('restored', 'item-1', expect.any(Blob)))
    expect(await screen.findByText('Photo saved. It is now visible on your public listing.')).toBeInTheDocument()
    expect(screen.getByRole('img', { name: 'Photo of Cordless drill' })).toBeInTheDocument()
  })

  it('shows a public member profile and their listings without account contact details', async () => {
    vi.mocked(itemsApi.getListings).mockResolvedValue({ items: [{ ...listing, ownerId: 'neighbor' }], page: 1, pageSize: 20, totalCount: 1 })
    open('/members/neighbor')

    expect(await screen.findByRole('heading', { name: 'Community Maker' })).toBeInTheDocument()
    expect(await screen.findByRole('link', { name: 'Cordless drill' })).toBeInTheDocument()
    expect(screen.getByText('I share tools.')).toBeInTheDocument()
    expect(screen.queryByText(email)).not.toBeInTheDocument()
    expect(profilesApi.getPublicProfile).toHaveBeenCalledWith('neighbor')
    expect(vi.mocked(itemsApi.getListings).mock.lastCall?.[0].get('ownerId')).toBe('neighbor')
  })

  it('retries public listings on a member profile after a failed read', async () => {
    vi.mocked(itemsApi.getListings).mockRejectedValueOnce(new Error('Network unavailable'))
    const user = open('/members/neighbor')
    expect(await screen.findByText('Public listings could not be loaded.')).toBeInTheDocument()
    expect(screen.queryByText('Loading listings…')).not.toBeInTheDocument()
    vi.mocked(itemsApi.getListings).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0 })
    await user.click(screen.getByRole('button', { name: 'Try loading again' }))
    expect(await screen.findByText('No public listings yet.')).toBeInTheDocument()
  })

  it('lets a member review a completed handover on the other member profile', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(profilesApi.getReviewOpportunities).mockResolvedValue([{ transactionType: 'Donation', transactionId: 'handover-1', reviewedUserId: 'neighbor', memberName: 'Community Maker', itemTitle: 'Cordless drill' }])
    vi.mocked(profilesApi.createMemberReview).mockResolvedValue({ id: 'review-1', reviewerId: 'member', reviewerName: 'ShareCircle member', reviewedUserId: 'neighbor', transactionType: 'Donation', transactionId: 'handover-1', rating: 5, comment: 'Helpful', createdAt: new Date().toISOString() })
    const user = open('/members/neighbor')
    await screen.findByRole('heading', { name: 'Review this member' })
    await user.type(screen.getByLabelText('Comment (optional)'), 'Helpful')
    await user.click(screen.getByRole('button', { name: 'Post review' }))
    await waitFor(() => expect(profilesApi.createMemberReview).toHaveBeenCalledWith('restored', {
      transactionType: 'Donation', transactionId: 'handover-1', rating: 5, comment: 'Helpful',
    }))
  })

  it('lets a signed-in member choose their public details', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(profilesApi.getPublicProfile).mockResolvedValue({ ...publicProfile, userId: 'member' })
    const user = open('/profile/edit')
    await user.type(await screen.findByLabelText('Public display name'), 'Community Maker')
    await user.type(screen.getByLabelText('City'), 'Colombo')
    await user.type(screen.getByLabelText('Short bio'), 'I share tools.')
    await user.click(screen.getByRole('button', { name: 'Save public profile' }))

    expect(profilesApi.updateMyPublicProfile).toHaveBeenCalledWith('restored', {
      displayName: 'Community Maker', city: 'Colombo', bio: 'I share tools.',
    })
    expect(await screen.findByRole('heading', { name: 'Community Maker' })).toBeInTheDocument()
    expect(screen.getByTestId('route')).toHaveTextContent('/members/member')
  })

  it('sends a borrowing request for an available neighbor item', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValue({ ...listing, ownerId: 'neighbor' })
    const user = open('/listings/item-1')

    await user.type(await screen.findByLabelText('Pickup date'), '2027-01-10')
    await user.type(screen.getByLabelText('Return date'), '2027-01-12')
    await user.click(screen.getByRole('button', { name: 'Send borrowing request' }))
    await waitFor(() => expect(borrowingApi.createBorrowRequest).toHaveBeenCalledWith('restored', {
      listingId: 'item-1', startDate: '2027-01-10', endDate: '2027-01-12',
    }))
    expect(await screen.findByText('Borrowing request sent. The owner can now review it.')).toBeInTheDocument()
  })

  it('lets a listing owner approve an incoming request', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let approved = false
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction === 'incoming' && group === 'Ongoing' ? [{ ...borrowRequest, status: approved ? 'Approved' as const : 'Pending' as const }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(borrowingApi.changeBorrowRequest).mockImplementation(async () => {
      approved = true
      return { ...borrowRequest, status: 'Approved' }
    })
    const user = open('/borrowing?view=received')

    await user.click(await screen.findByRole('button', { name: 'Approve' }))
    expect(borrowingApi.changeBorrowRequest).toHaveBeenCalledWith('restored', 'request-1', 'approve')
    expect(await screen.findByText('Approved')).toBeInTheDocument()
  })

  it('switches borrowing status under either request direction', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction !== 'outgoing' ? [] : group === 'Ongoing' ? [borrowRequest]
        : group === 'Completed' ? [{ ...borrowRequest, id: 'completed-1', status: 'Completed' as const,
          borrowerReturnConditionReported: true }]
          : [{ ...borrowRequest, id: 'closed-1', status: 'Declined' as const }]
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    const user = open('/borrowing?completedSentPage=2')

    await waitFor(() => expect(within(screen.getByRole('region', { name: 'Ongoing requests' })).getByText('Pending')).toBeInTheDocument())
    expect(screen.getByRole('navigation', { name: 'Request status' })).toHaveTextContent('OngoingCompletedClosed')
    expect(screen.queryByRole('region', { name: 'Completed requests' })).not.toBeInTheDocument()
    await user.click(screen.getByRole('link', { name: 'Completed' }))
    await waitFor(() => expect(within(screen.getByRole('region', { name: 'Completed requests' })).getByText('Completed')).toBeInTheDocument())
    expect(borrowingApi.getBorrowRequests).toHaveBeenCalledWith('restored', 'outgoing', 2, 'Completed')
    await user.click(screen.getByRole('link', { name: 'Closed' }))
    await waitFor(() => expect(within(screen.getByRole('region', { name: 'Closed requests' })).getByText('Declined')).toBeInTheDocument())
    expect(screen.getAllByRole('link', { name: 'Requests I received' })).toHaveLength(1)
    await user.click(screen.getByRole('link', { name: 'Requests I received' }))
    expect(borrowingApi.getBorrowRequests).toHaveBeenCalledWith('restored', 'incoming', 1, 'Closed')
    expect(screen.getAllByRole('link', { name: 'Requests I sent' })).toHaveLength(1)
  })

  it('offers a retry instead of showing endless loading after borrowing requests fail', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0 }
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction) => {
      if (direction === 'incoming') throw new Error('Network unavailable')
      return emptyPage
    })
    const user = open('/borrowing?view=received')

    expect(await screen.findByText('Borrowing requests could not be loaded.')).toBeInTheDocument()
    expect(screen.queryByText('Loading requests…')).not.toBeInTheDocument()
    vi.mocked(borrowingApi.getBorrowRequests).mockResolvedValue(emptyPage)
    await user.click(screen.getByRole('button', { name: 'Try loading again' }))
    expect(await screen.findByText('No ongoing requests.')).toBeInTheDocument()
  })

  it('rejects requests from an API that ignores the selected status group', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(borrowingApi.getBorrowRequests).mockResolvedValue({
      items: [{ ...borrowRequest, status: 'Approved', transactionStatus: 'Active' }],
      page: 1, pageSize: 20, totalCount: 1,
    })
    open('/borrowing?group=closed')

    expect(await screen.findByText('Borrowing requests came from an outdated API. Restart the API and try again.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Start return' })).not.toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Closed requests' })).not.toBeInTheDocument()
  })

  it('shows a compact photo in a borrowing request when one exists', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction === 'incoming' && group === 'Ongoing' ? [borrowRequest] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(borrowingApi.getBorrowRequestPhoto).mockResolvedValue(new Blob(['photo'], { type: 'image/png' }))
    class TestUrl extends URL {
      static createObjectURL() { return 'blob:request-photo' }
      static revokeObjectURL() { /* Cleaned up by the component. */ }
    }
    vi.stubGlobal('URL', TestUrl)
    try {
      open('/borrowing?view=received')
      expect(await screen.findByRole('img', { name: 'Photo of Cordless drill' })).toHaveAttribute('src', 'blob:request-photo')
      expect(borrowingApi.getBorrowRequestPhoto).toHaveBeenCalledWith('restored', 'request-1')
    } finally {
      vi.unstubAllGlobals()
    }
  })

  it('lets an owner confirm handover and shows the next participant step', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let confirmed = false
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction === 'incoming' && group === 'Ongoing' ? [{ ...borrowRequest, status: 'Approved' as const,
        transactionStatus: 'Reserved' as const, ownerHandoverConfirmed: confirmed }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(borrowingApi.changeBorrowRequest).mockImplementation(async () => {
      confirmed = true
      return { ...borrowRequest, status: 'Approved', transactionStatus: 'Reserved', ownerHandoverConfirmed: true }
    })
    const user = open('/borrowing?view=received')
    await user.click(await screen.findByRole('button', { name: 'Confirm handover' }))
    expect(borrowingApi.changeBorrowRequest).toHaveBeenCalledWith('restored', 'request-1', 'handover/confirm-owner')
    expect(await screen.findByText(/Owner confirmed; waiting for borrower/)).toBeInTheDocument()
  })

  it('lets an owner report item condition after a completed return', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let reported = false
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction === 'incoming' && group === 'Completed' ? [{ ...borrowRequest, status: 'Completed' as const,
        transactionStatus: 'Completed' as const, returnConditionReported: reported }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(borrowingApi.recordReturnCondition).mockImplementation(async () => {
      reported = true
      return { ...borrowRequest, returnConditionReported: true }
    })
    const user = open('/borrowing?view=received&group=completed')
    await user.selectOptions(await screen.findByLabelText('Condition'), 'Fair')
    await user.type(screen.getByLabelText('Note (optional)'), 'Small scratch')
    await user.click(screen.getByRole('button', { name: 'Save condition report' }))
    expect(borrowingApi.recordReturnCondition).toHaveBeenCalledWith('restored', 'request-1', 'Fair', 'Small scratch', 'owner')
    expect(await screen.findByText('Your return condition is recorded in the item history.')).toBeInTheDocument()
  })

  it('lets a borrower report the completed return separately', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let reported = false
    vi.mocked(borrowingApi.getBorrowRequests).mockImplementation(async (_token, direction, _page, group) => {
      const items = direction === 'outgoing' && group === 'Completed' ? [{ ...borrowRequest, status: 'Completed' as const,
        transactionStatus: 'Completed' as const, borrowerReturnConditionReported: reported }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(borrowingApi.recordReturnCondition).mockImplementation(async () => {
      reported = true
      return { ...borrowRequest, borrowerReturnConditionReported: true }
    })
    const user = open('/borrowing?group=completed')
    await user.selectOptions(await screen.findByLabelText('Condition'), 'Good')
    await user.click(screen.getByRole('button', { name: 'Save condition report' }))
    expect(borrowingApi.recordReturnCondition).toHaveBeenCalledWith('restored', 'request-1', 'Good', '', 'borrower')
    expect(await screen.findByText('Your return condition is recorded in the item history.')).toBeInTheDocument()
  })

  it('sends a donation request for a neighbor donation listing', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValue({ ...listing, ownerId: 'neighbor', listingType: 'Donate' })
    const user = open('/listings/item-1')
    await user.click(await screen.findByRole('button', { name: 'Request donation' }))
    expect(donationsApi.createDonationRequest).toHaveBeenCalledWith('restored', 'item-1')
    expect(await screen.findByText('Donation request sent. The owner can now review it.')).toBeInTheDocument()
  })

  it('lets a donation owner approve and confirm handover', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let step = 0
    vi.mocked(donationsApi.getDonationRequests).mockImplementation(async (_token, direction) => {
      const items = direction === 'incoming' ? [{ ...donationRequest,
        status: step > 0 ? 'Approved' as const : 'Pending' as const,
        ownerHandoverConfirmed: step > 1 }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(donationsApi.changeDonationRequest).mockImplementation(async () => {
      step++
      return { ...donationRequest, status: 'Approved', ownerHandoverConfirmed: step > 1 }
    })
    const user = open('/donations')
    await user.click(await screen.findByRole('button', { name: 'Approve donation' }))
    await user.click(await screen.findByRole('button', { name: 'Confirm handover' }))
    expect(donationsApi.changeDonationRequest).toHaveBeenNthCalledWith(1, 'restored', 'donation-1', 'approve')
    expect(donationsApi.changeDonationRequest).toHaveBeenNthCalledWith(2, 'restored', 'donation-1', 'handover/confirm-owner')
    expect(await screen.findByText('Owner confirmed; waiting for recipient')).toBeInTheDocument()
  })

  it('retries donation requests without leaving endless loading after a read failure', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0 }
    vi.mocked(donationsApi.getDonationRequests).mockImplementation(async (_token, direction) => {
      if (direction === 'incoming') throw new Error('Network unavailable')
      return emptyPage
    })
    const user = open('/donations')

    expect(await screen.findByText('Donation requests could not be loaded.')).toBeInTheDocument()
    expect(screen.queryByText('Loading requests…')).not.toBeInTheDocument()
    vi.mocked(donationsApi.getDonationRequests).mockResolvedValue(emptyPage)
    await user.click(screen.getByRole('button', { name: 'Try loading again' }))
    expect(await screen.findByText('No sent donation requests yet.')).toBeInTheDocument()
  })

  it('sends an exchange request with one owned available item', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValue({ ...listing, ownerId: 'neighbor', listingType: 'Exchange' })
    vi.mocked(exchangesApi.getMyExchangeOffers).mockResolvedValue([{ ...listing, id: 'item-2', title: 'Garden rake', listingType: 'Exchange' }])
    const user = open('/listings/item-1')
    await user.selectOptions(await screen.findByLabelText('Your item to offer'), 'item-2')
    await user.click(screen.getByRole('button', { name: 'Send exchange request' }))
    expect(exchangesApi.createExchangeRequest).toHaveBeenCalledWith('restored', 'item-1', 'item-2')
    expect(await screen.findByText('Exchange request sent. The owner can now review your offer.')).toBeInTheDocument()
  })

  it('lets both exchange participants confirm in their own request view', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    let confirmed = false
    vi.mocked(exchangesApi.getExchangeRequests).mockImplementation(async (_token, direction) => {
      const items = direction === 'outgoing' ? [{ ...exchangeRequest, status: 'Approved' as const,
        requesterConfirmed: confirmed }] : []
      return { items, page: 1, pageSize: 20, totalCount: items.length }
    })
    vi.mocked(exchangesApi.changeExchangeRequest).mockImplementation(async () => {
      confirmed = true
      return { ...exchangeRequest, status: 'Approved', requesterConfirmed: true }
    })
    const user = open('/exchanges')
    await user.click(await screen.findByRole('button', { name: 'Confirm swap' }))
    expect(exchangesApi.changeExchangeRequest).toHaveBeenCalledWith('restored', 'exchange-1', 'confirm')
    expect(await screen.findByText('You confirmed; waiting for the other member')).toBeInTheDocument()
  })

  it('retries exchange requests without leaving endless loading after a read failure', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const emptyPage = { items: [], page: 1, pageSize: 20, totalCount: 0 }
    vi.mocked(exchangesApi.getExchangeRequests).mockImplementation(async (_token, direction) => {
      if (direction === 'incoming') throw new Error('Network unavailable')
      return emptyPage
    })
    const user = open('/exchanges')

    expect(await screen.findByText('Exchange requests could not be loaded.')).toBeInTheDocument()
    expect(screen.queryByText('Loading requests…')).not.toBeInTheDocument()
    vi.mocked(exchangesApi.getExchangeRequests).mockResolvedValue(emptyPage)
    await user.click(screen.getByRole('button', { name: 'Try loading again' }))
    expect(await screen.findByText('No sent exchange requests yet.')).toBeInTheDocument()
  })

  it('shows a request dot and a bottom-right activity message without a refresh', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(notificationsApi.getNotifications).mockResolvedValue({
      borrowingUnread: 1, donationsUnread: 0, exchangesUnread: 0, messagesUnread: 0,
      items: [{ id: 'notice-1', category: 'Borrowing', message: 'A member requested to borrow your drill.',
        targetPath: '/borrowing', createdAt: expiresLater(), seen: false }],
    })
    const user = open('/listings')
    expect(await screen.findByLabelText('1 unread borrowing updates')).toBeInTheDocument()
    expect(await screen.findByText('A member requested to borrow your drill.')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'View request' }))
    expect(screen.getByTestId('route')).toHaveTextContent('/borrowing')
    await waitFor(() => expect(notificationsApi.markCategoryRead).toHaveBeenCalledWith('restored', 'Borrowing'))
  })

  it('opens a private conversation from a neighbor listing', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(itemsApi.getListing).mockResolvedValue({ ...listing, ownerId: 'neighbor' })
    const user = open('/listings/item-1')
    await user.click(await screen.findByRole('button', { name: 'Message owner' }))
    expect(messagesApi.startMessageThread).toHaveBeenCalledWith('restored', 'item-1')
    expect(await screen.findByRole('heading', { name: 'Messages' })).toBeInTheDocument()
    expect(screen.getByTestId('route')).toHaveTextContent('/messages/thread-1')
  })

  it('shows the date of the latest message on each conversation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    const updatedAt = '2026-12-19T08:30:00Z'
    vi.mocked(messagesApi.getMessageThreads).mockResolvedValue({ items: [{ ...messageThread, updatedAt, lastMessagePreview: 'See you tomorrow' }], page: 1, pageSize: 20, totalCount: 1 })
    open('/messages')
    expect(await screen.findByText('See you tomorrow')).toBeInTheDocument()
    expect(screen.getByText(/Last message:/)).toBeInTheDocument()
    expect(screen.getByText(/Last message:/).querySelector('time')).toHaveAttribute('dateTime', updatedAt)
  })

  it('sends a private message and refreshes the conversation', async () => {
    vi.mocked(api.refreshBrowserSession).mockResolvedValue({ accessToken: 'restored', accessTokenExpiresAt: expiresLater() })
    vi.mocked(messagesApi.sendDirectMessage).mockResolvedValue({
      id: 'message-1', senderId: 'member', body: 'Is it available?', createdAt: expiresLater(),
    })
    vi.mocked(messagesApi.getMessageThread)
      .mockResolvedValueOnce({ thread: messageThread, items: [], page: 1, pageSize: 50, totalCount: 0 })
      .mockResolvedValueOnce({ thread: messageThread, items: [{ id: 'message-1', senderId: 'member',
        body: 'Is it available?', createdAt: expiresLater() }], page: 1, pageSize: 50, totalCount: 1 })
    const user = open('/messages/thread-1')
    expect(await screen.findByRole('link', { name: 'Open item listing' })).toHaveAttribute('href', '/listings/item-1')
    await user.type(await screen.findByLabelText('Your message'), 'Is it available?')
    await user.click(screen.getByRole('button', { name: 'Send message' }))
    expect(messagesApi.sendDirectMessage).toHaveBeenCalledWith('restored', 'thread-1', 'Is it available?')
    expect(await screen.findByText('Is it available?')).toBeInTheDocument()
  })
})
