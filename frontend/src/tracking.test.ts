import { describe, expect, it } from 'vitest'
import { linkHref, taggedPageUrl } from './tracking'

describe('taggedPageUrl', () => {
  it('adds the platform as the src tag on the site root', () => {
    expect(taggedPageUrl('https://links.example.com', 'instagram')).toBe('https://links.example.com/?src=instagram')
  })
})

describe('linkHref', () => {
  it('routes through the click counter with the visit source', () => {
    expect(linkHref('abc', 'tiktok')).toBe('/r/abc?src=tiktok')
  })

  it('omits the tag when the source is not known yet', () => {
    expect(linkHref('abc', null)).toBe('/r/abc')
  })
})
