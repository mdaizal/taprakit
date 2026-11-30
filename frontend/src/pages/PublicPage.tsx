import { useEffect, useState, type CSSProperties } from 'react'
import { api } from '../api'
import { PlatformIcon } from '../components/PlatformIcon'
import { linkHref, platformName } from '../tracking'
import type { PublicPage as Page } from '../types'
import { trackVisitOnce } from '../visit'
import './public.css'

export function PublicPage() {
  const tag = new URLSearchParams(window.location.search).get('src')
  const [page, setPage] = useState<Page | null>(null)
  const [failed, setFailed] = useState(false)
  const [source, setSource] = useState<string | null>(tag)

  useEffect(() => {
    api.publicPage().then(setPage, () => setFailed(true))
  }, [])

  // Counted from the browser after the page renders: link-preview crawlers never get this far.
  useEffect(() => {
    if (page) void trackVisitOnce(tag).then(setSource)
  }, [page, tag])

  useEffect(() => {
    if (page) document.title = page.profile.displayName
  }, [page])

  if (failed) {
    return (
      <main className="bio">
        <p className="bio-empty">This page could not load. Refresh to try again.</p>
      </main>
    )
  }

  if (!page) return <main className="bio" aria-busy="true" />

  const { profile, social, affiliate } = page

  return (
    <main className="bio">
      <header className="bio-head">
        {profile.avatarUrl && <img className="bio-avatar" src={profile.avatarUrl} alt="" width={88} height={88} />}
        <h1 className="bio-name">{profile.displayName}</h1>
        {profile.bio && <p className="bio-text">{profile.bio}</p>}
      </header>

      {social.length > 0 && (
        <nav aria-label="Social profiles">
          <ul className="socials">
            {social.map((link) => (
              <li key={link.id}>
                <a className="social" href={linkHref(link.id, source)} aria-label={link.title || platformName(link.platform ?? '')}>
                  <PlatformIcon platform={link.platform} />
                </a>
              </li>
            ))}
          </ul>
        </nav>
      )}

      {affiliate.length > 0 ? (
        <section aria-label="Links">
          <ul className="tags">
            {affiliate.map((link, i) => (
              <li key={link.id} className="tag-item" style={{ '--i': i } as CSSProperties}>
                <a className="tag" href={linkHref(link.id, source)}>
                  <span className="tag-hole" aria-hidden="true" />
                  <span className="tag-title">{link.title}</span>
                  {link.platform && <span className="tag-note">{link.platform}</span>}
                </a>
              </li>
            ))}
          </ul>
        </section>
      ) : (
        social.length === 0 && <p className="bio-empty">No links yet.</p>
      )}
    </main>
  )
}
