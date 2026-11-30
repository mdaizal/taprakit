import { useEffect, useState } from 'react'
import { api, authOrigin } from '../api'
import { LinksPanel } from '../admin/LinksPanel'
import { ProfilePanel } from '../admin/ProfilePanel'
import { SharePanel } from '../admin/SharePanel'
import { StatsPanel } from '../admin/StatsPanel'
import type { Me } from '../types'
import './admin.css'

const TABS = [
  { id: 'links', label: 'Links' },
  { id: 'profile', label: 'Profile' },
  { id: 'share', label: 'Share links' },
  { id: 'stats', label: 'Stats' },
] as const

type TabId = (typeof TABS)[number]['id']

export default function AdminPage() {
  const [me, setMe] = useState<Me | null | undefined>(undefined)
  const [tab, setTab] = useState<TabId>('links')
  const notAllowed = new URLSearchParams(window.location.search).get('error') === 'not-allowed'

  useEffect(() => {
    document.title = 'Manage your page'
    // 401 means signed out; any other failure also lands on the sign-in screen.
    api.me().then(setMe, () => setMe(null))
  }, [])

  if (me === undefined) return <main className="admin" aria-busy="true" />

  if (me === null) {
    return (
      <main className="admin admin-signin">
        <h1 className="admin-title">Manage your page</h1>
        {notAllowed && (
          <p className="notice notice-error" role="alert">
            That Google account can't manage this page. Sign in with the owner's account.
          </p>
        )}
        <p className="muted">Add links, choose which ones show, and see where your visitors come from.</p>
        <a className="button button-primary" href={`${authOrigin}/auth/login?returnUrl=/admin`}>
          Sign in with Google
        </a>
      </main>
    )
  }

  async function signOut() {
    await api.logout().catch(() => undefined)
    setMe(null)
  }

  return (
    <main className="admin">
      <header className="admin-head">
        <h1 className="admin-title">Manage your page</h1>
        <div className="admin-account">
          <span className="muted">{me.email}</span>
          <a href="/" target="_blank" rel="noreferrer">
            View page
          </a>
          <button type="button" className="button-link" onClick={signOut}>
            Sign out
          </button>
        </div>
      </header>

      <div className="tabs" role="tablist" aria-label="Sections">
        {TABS.map((t) => (
          <button
            key={t.id}
            type="button"
            role="tab"
            id={`tab-${t.id}`}
            aria-selected={tab === t.id}
            aria-controls={`panel-${t.id}`}
            className="tab"
            onClick={() => setTab(t.id)}
          >
            {t.label}
          </button>
        ))}
      </div>

      <section className="panel" role="tabpanel" id={`panel-${tab}`} aria-labelledby={`tab-${tab}`}>
        {tab === 'links' && <LinksPanel />}
        {tab === 'profile' && <ProfilePanel />}
        {tab === 'share' && <SharePanel />}
        {tab === 'stats' && <StatsPanel />}
      </section>
    </main>
  )
}
