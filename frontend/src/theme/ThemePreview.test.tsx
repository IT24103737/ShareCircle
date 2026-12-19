import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it } from 'vitest'
import { ThemePreview } from './ThemePreview'

beforeEach(() => { localStorage.clear() })
afterEach(() => { delete document.documentElement.dataset.theme; localStorage.clear() })

it('saves the chosen appearance across remounts', async () => {
  const user = userEvent.setup()
  const view = render(<ThemePreview />)
  expect(document.documentElement.dataset.theme).toBe('forest')

  await user.click(screen.getByRole('button', { name: 'Appearance' }))
  expect(screen.queryByRole('button', { name: /Warm Ivory|Coastal Teal/ })).not.toBeInTheDocument()
  await user.click(screen.getByRole('button', { name: 'Slate + Sage (light)' }))
  expect(document.documentElement.dataset.theme).toBe('slate')
  expect(localStorage.getItem('sharecircle-appearance')).toBe('slate')

  view.unmount()
  render(<ThemePreview />)
  expect(document.documentElement.dataset.theme).toBe('slate')
})

it('returns to the dark palette when selected', async () => {
  localStorage.setItem('sharecircle-appearance', 'slate')
  const user = userEvent.setup()
  render(<ThemePreview />)
  await user.click(screen.getByRole('button', { name: 'Appearance' }))
  await user.click(screen.getByRole('button', { name: 'Forest' }))
  expect(document.documentElement.dataset.theme).toBe('forest')
  expect(localStorage.getItem('sharecircle-appearance')).toBe('forest')
})
