import {
  siFacebook,
  siInstagram,
  siPinterest,
  siSnapchat,
  siTelegram,
  siThreads,
  siTiktok,
  siWhatsapp,
  siX,
  siYoutube,
} from 'simple-icons'

// Brand marks from Simple Icons (CC0), on a 24x24 grid.
const BRAND_PATHS: Record<string, string> = {
  instagram: siInstagram.path,
  tiktok: siTiktok.path,
  youtube: siYoutube.path,
  facebook: siFacebook.path,
  x: siX.path,
  threads: siThreads.path,
  pinterest: siPinterest.path,
  snapchat: siSnapchat.path,
  whatsapp: siWhatsapp.path,
  telegram: siTelegram.path,
}

interface Props {
  platform: string | null
  size?: number
}

/** Decorative: the link around it carries the accessible name. */
export function PlatformIcon({ platform, size = 22 }: Props) {
  const common = { width: size, height: size, viewBox: '0 0 24 24', 'aria-hidden': true, focusable: false } as const
  const brand = platform ? BRAND_PATHS[platform] : undefined

  if (brand) {
    return (
      <svg {...common} fill="currentColor">
        <path d={brand} />
      </svg>
    )
  }

  if (platform === 'linkedin') {
    return (
      <svg {...common} fill="currentColor">
        <rect x="3" y="9" width="4" height="12" rx="0.5" />
        <circle cx="5" cy="4.8" r="2.3" />
        <path d="M10 9h3.8v1.7c.6-1 1.9-2 4-2 3.3 0 4.2 2.1 4.2 5.2V21h-4v-6.3c0-1.5-.3-2.7-1.9-2.7s-2.1 1.2-2.1 2.7V21h-4z" />
      </svg>
    )
  }

  if (platform === 'email') {
    return (
      <svg {...common} fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round">
        <rect x="3" y="5" width="18" height="14" rx="2" />
        <path d="m3.5 6.5 8.5 7 8.5-7" />
      </svg>
    )
  }

  return (
    <svg {...common} fill="none" stroke="currentColor" strokeWidth="2">
      <circle cx="12" cy="12" r="9" />
      <path d="M3 12h18M12 3c2.6 2.5 3.8 5.5 3.8 9s-1.2 6.5-3.8 9c-2.6-2.5-3.8-5.5-3.8-9S9.4 5.5 12 3Z" />
    </svg>
  )
}
