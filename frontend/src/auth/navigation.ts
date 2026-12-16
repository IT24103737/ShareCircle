interface AuthNavigation {
  from?: string
  email?: string
  notice?: string
}

export function authNavigation(state: unknown): AuthNavigation {
  return typeof state === 'object' && state !== null ? state as AuthNavigation : {}
}

export function returnPath(state: unknown) {
  const { from } = authNavigation(state)
  if (typeof from !== 'string' || !from.startsWith('/')) return '/dashboard'

  try {
    const origin = 'https://sharecircle.invalid'
    const destination = new URL(from, origin)
    if (destination.origin !== origin ||
      /^\/(login|register|verify|forgot-password|reset-password)(\/|$)/.test(destination.pathname)) {
      return '/dashboard'
    }
    return `${destination.pathname}${destination.search}${destination.hash}`
  } catch {
    return '/dashboard'
  }
}
