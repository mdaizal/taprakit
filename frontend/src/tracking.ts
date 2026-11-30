/** Platforms you can make a tagged link for. Keep in sync with TrafficSource.Platforms in the API. */
export const PLATFORMS = [
  'instagram',
  'tiktok',
  'youtube',
  'facebook',
  'x',
  'threads',
  'linkedin',
  'pinterest',
  'snapchat',
  'whatsapp',
  'telegram',
  'email',
] as const

/** Social link icons: every tracked platform plus a plain website. */
export const SOCIAL_PLATFORMS = [...PLATFORMS, 'website'] as const

const NAMES: Record<string, string> = {
  instagram: 'Instagram',
  tiktok: 'TikTok',
  youtube: 'YouTube',
  facebook: 'Facebook',
  x: 'X',
  threads: 'Threads',
  linkedin: 'LinkedIn',
  pinterest: 'Pinterest',
  snapchat: 'Snapchat',
  whatsapp: 'WhatsApp',
  telegram: 'Telegram',
  email: 'Email',
  website: 'Website',
  direct: 'Direct or unknown',
  other: 'Other sites',
}

export const platformName = (key: string) => NAMES[key] ?? key

/** The URL to put in a platform's bio, e.g. https://you.site/?src=instagram. */
export function taggedPageUrl(origin: string, platform: string): string {
  const url = new URL('/', origin)
  url.searchParams.set('src', platform)
  return url.toString()
}

/** Where a link on the public page points: through the click counter, carrying the visit's source. */
export function linkHref(linkId: string, source: string | null): string {
  return source ? `/r/${linkId}?src=${encodeURIComponent(source)}` : `/r/${linkId}`
}
