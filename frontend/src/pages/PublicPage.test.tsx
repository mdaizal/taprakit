import { render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { PublicPage as Page } from '../types'
import { resetVisitForTests } from '../visit'
import { PublicPage } from './PublicPage'

const page: Page = {
  profile: { displayName: 'Aina', bio: 'Runner and gear nerd.', avatarUrl: null },
  social: [{ id: 's1', title: 'Instagram', platform: 'instagram' }],
  affiliate: [{ id: 'a1', title: 'Trail shoes', platform: 'Shopee' }],
}

function mockApi(source: string) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, _init?: RequestInit) => {
    const body = String(input).includes('/api/track/visit') ? { source } : page
    return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('PublicPage', () => {
  beforeEach(() => resetVisitForTests())
  afterEach(() => {
    vi.unstubAllGlobals()
    window.history.replaceState(null, '', '/')
  })

  it('shows the profile and links, routed through the click counter with the visit source', async () => {
    window.history.replaceState(null, '', '/?src=ig')
    const fetchMock = mockApi('instagram')

    render(<PublicPage />)

    expect(await screen.findByRole('heading', { name: 'Aina' })).toBeInTheDocument()
    await waitFor(() =>
      expect(screen.getByRole('link', { name: /Trail shoes/ })).toHaveAttribute('href', '/r/a1?src=instagram'),
    )
    expect(screen.getByRole('link', { name: 'Instagram' })).toHaveAttribute('href', '/r/s1?src=instagram')

    const visitCall = fetchMock.mock.calls.find(([url]) => String(url).includes('/api/track/visit'))
    expect(JSON.parse(String(visitCall?.[1]?.body))).toMatchObject({ src: 'ig' })
  })

  it('counts the visit once even if the page renders again', async () => {
    const fetchMock = mockApi('direct')
    const { unmount } = render(<PublicPage />)
    await screen.findByRole('heading', { name: 'Aina' })
    unmount()
    render(<PublicPage />)
    await screen.findByRole('heading', { name: 'Aina' })

    await waitFor(() => {
      const visits = fetchMock.mock.calls.filter(([url]) => String(url).includes('/api/track/visit'))
      expect(visits).toHaveLength(1)
    })
  })
})
