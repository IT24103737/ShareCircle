import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import axios from 'axios'
import { expect, it, vi } from 'vitest'
import { ModerationPanel } from './ModerationPanel'

vi.mock('axios', async importOriginal => {
  const actual = await importOriginal<typeof import('axios')>()
  return { ...actual, default: { ...actual.default, get: vi.fn(), put: vi.fn() } }
})

it('requires a reason when hiding a listing', async () => {
  vi.mocked(axios.get).mockImplementation(async url => ({ data: String(url).endsWith('members')
    ? { items: [], page: 1, totalCount: 0 }
    : String(url).endsWith('community-requests')
      ? { items: [{ id: 'request-1', title: 'Need a chair', isClosed: false, isModerated: false }], page: 1, totalCount: 1 }
      : { items: [{ id: 'listing-1', title: 'Community drill', status: 'Available', isModerated: false }], page: 1, totalCount: 1 } }))
  vi.mocked(axios.put).mockResolvedValue({ status: 204 })
  const user = userEvent.setup()
  render(<ModerationPanel token="test-access" />)
  await screen.findByText('Community drill')
  await user.type(screen.getAllByLabelText('Moderation reason')[0], 'Unsafe content')
  await user.click(screen.getByRole('button', { name: 'Hide listing' }))
  await waitFor(() => expect(axios.put).toHaveBeenCalledWith('/api/moderation/listings/listing-1',
    { restricted: true, reason: 'Unsafe content' }, expect.objectContaining({ timeout: 15000 })))
  await user.type(screen.getAllByLabelText('Moderation reason')[1], 'Spam request')
  await user.click(screen.getByRole('button', { name: 'Hide community request' }))
  await waitFor(() => expect(axios.put).toHaveBeenCalledWith('/api/moderation/community-requests/request-1',
    { restricted: true, reason: 'Spam request' }, expect.objectContaining({ timeout: 15000 })))
})
