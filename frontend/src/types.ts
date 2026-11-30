export type LinkKind = 'social' | 'affiliate'

export interface PublicLink {
  id: string
  title: string
  platform: string | null
}

export interface Profile {
  displayName: string
  bio: string
  avatarUrl: string | null
}

export interface PublicPage {
  profile: Profile
  social: PublicLink[]
  affiliate: PublicLink[]
}

export interface Link {
  id: string
  kind: LinkKind
  title: string
  url: string
  platform: string | null
  enabled: boolean
  sortOrder: number
  createdAt: string
  updatedAt: string
}

export interface LinkInput {
  kind: LinkKind
  title: string
  url: string
  platform: string | null
  enabled: boolean
}

export interface Me {
  email: string
  name: string | null
  picture: string | null
}

export interface SourceCount {
  source: string
  count: number
}

export interface LinkStats {
  linkId: string
  title: string
  kind: LinkKind | null
  clicks: number
  bySource: SourceCount[]
}

export interface DailyStats {
  date: string
  visits: number
  clicks: number
}

export interface Stats {
  from: string
  to: string
  totalVisits: number
  totalClicks: number
  visitsBySource: SourceCount[]
  clicksBySource: SourceCount[]
  links: LinkStats[]
  daily: DailyStats[]
}

/** ProblemDetails from the API, with its stable code and any field errors. */
export interface Problem {
  status: number
  code?: string
  detail?: string
  errors?: Record<string, string[]>
}
