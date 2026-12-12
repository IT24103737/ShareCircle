import { render, screen } from '@testing-library/react'
import { describe, it, expect } from 'vitest'
import App from './App'

describe('ShareCircle App', () => {
  it('renders the ShareCircle heading', () => {
    render(<App />)

    expect(
      screen.getByRole('heading', { name: 'ShareCircle' })
    ).toBeInTheDocument()
  })

  it('renders the application slogan', () => {
    render(<App />)

    expect(
      screen.getByText('Share More. Waste Less.')
    ).toBeInTheDocument()
  })

  it('renders the Get Started button', () => {
    render(<App />)

    expect(
      screen.getByRole('button', { name: 'Get Started' })
    ).toBeInTheDocument()
  })
})