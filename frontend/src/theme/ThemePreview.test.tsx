import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, it } from 'vitest'
import { ThemePreview } from './ThemePreview'

afterEach(() => { delete document.documentElement.dataset.theme })

it('previews palettes and restores forest when remounted', async () => {
  const user = userEvent.setup()
  const view = render(<ThemePreview />)
  expect(document.documentElement.dataset.theme).toBe('forest')

  await user.click(screen.getByRole('button', { name: 'Preview colors' }))
  await user.click(screen.getByRole('button', { name: 'Warm Ivory' }))
  expect(document.documentElement.dataset.theme).toBe('warm')

  view.unmount()
  render(<ThemePreview />)
  expect(document.documentElement.dataset.theme).toBe('forest')
})
