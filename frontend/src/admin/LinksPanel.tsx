import { useEffect, useState } from 'react'
import { api, describeError } from '../api'
import { PlatformIcon } from '../components/PlatformIcon'
import type { Link, LinkInput, LinkKind } from '../types'
import { LinkForm } from './LinkForm'

const GROUPS: { kind: LinkKind; title: string; empty: string }[] = [
  { kind: 'affiliate', title: 'Affiliate links', empty: 'No affiliate links yet. Add one above.' },
  { kind: 'social', title: 'Social profiles', empty: 'No social profiles yet. They show as icons under your name.' },
]

function host(url: string) {
  try {
    return new URL(url).host || url
  } catch {
    return url
  }
}

export function LinksPanel() {
  const [links, setLinks] = useState<Link[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [editing, setEditing] = useState<string | null>(null)
  const [confirmDelete, setConfirmDelete] = useState<string | null>(null)

  useEffect(() => {
    api.links().then(setLinks, (e) => setError(describeError(e)))
  }, [])

  const replace = (updated: Link) => setLinks((all) => all?.map((l) => (l.id === updated.id ? updated : l)) ?? null)

  async function run(action: () => Promise<void>) {
    setError(null)
    try {
      await action()
    } catch (e) {
      setError(describeError(e))
    }
  }

  async function create(input: LinkInput) {
    const link = await api.createLink(input)
    setLinks((all) => [...(all ?? []), link])
  }

  async function save(id: string, input: LinkInput) {
    replace(await api.updateLink(id, input))
    setEditing(null)
  }

  const toggle = (link: Link) => run(async () => replace(await api.setEnabled(link.id, !link.enabled)))

  const remove = (id: string) =>
    run(async () => {
      await api.deleteLink(id)
      setLinks((all) => all?.filter((l) => l.id !== id) ?? null)
      setConfirmDelete(null)
    })

  // Moves a link one place within its group, then saves the order of every link.
  const move = (link: Link, delta: -1 | 1) =>
    run(async () => {
      if (!links) return
      const group = links.filter((l) => l.kind === link.kind)
      const from = group.findIndex((l) => l.id === link.id)
      const to = from + delta
      if (to < 0 || to >= group.length) return
      ;[group[from], group[to]] = [group[to], group[from]]
      const others = links.filter((l) => l.kind !== link.kind)
      const next = (link.kind === 'social' ? [...group, ...others] : [...others, ...group]).map((l, i) => ({ ...l, sortOrder: i }))
      setLinks(next)
      await api.reorder(next.map((l) => l.id))
    })

  return (
    <div className="stack">
      <div className="block">
        <h2 className="block-title">Add a link</h2>
        <LinkForm submitLabel="Add link" onSubmit={create} />
      </div>

      {error && (
        <p className="notice notice-error" role="alert">
          {error}
        </p>
      )}

      {links === null && !error && <p className="muted">Loading links…</p>}

      {links &&
        GROUPS.map((group) => {
          const items = links.filter((l) => l.kind === group.kind)
          return (
            <div className="block" key={group.kind}>
              <h2 className="block-title">{group.title}</h2>
              {items.length === 0 ? (
                <p className="muted">{group.empty}</p>
              ) : (
                <ul className="link-list">
                  {items.map((link, i) => (
                    <li key={link.id} className={link.enabled ? 'link-row' : 'link-row is-hidden'}>
                      {editing === link.id ? (
                        <LinkForm
                          initial={link}
                          submitLabel="Save changes"
                          onSubmit={(input) => save(link.id, input)}
                          onCancel={() => setEditing(null)}
                        />
                      ) : (
                        <>
                          <div className="link-main">
                            {link.kind === 'social' && <PlatformIcon platform={link.platform} size={18} />}
                            <div>
                              <p className="link-title">{link.title}</p>
                              <p className="link-host">{host(link.url)}</p>
                            </div>
                          </div>
                          <label className="switch">
                            <input type="checkbox" role="switch" checked={link.enabled} onChange={() => toggle(link)} />
                            <span>{link.enabled ? 'Shown' : 'Hidden'}</span>
                          </label>
                          <div className="link-actions">
                            <button type="button" className="icon-button" onClick={() => move(link, -1)} disabled={i === 0} aria-label={`Move ${link.title} up`}>
                              ↑
                            </button>
                            <button
                              type="button"
                              className="icon-button"
                              onClick={() => move(link, 1)}
                              disabled={i === items.length - 1}
                              aria-label={`Move ${link.title} down`}
                            >
                              ↓
                            </button>
                            <button type="button" className="button-link" onClick={() => setEditing(link.id)}>
                              Edit
                            </button>
                            {confirmDelete === link.id ? (
                              <>
                                <button type="button" className="button-link danger" onClick={() => remove(link.id)}>
                                  Confirm delete
                                </button>
                                <button type="button" className="button-link" onClick={() => setConfirmDelete(null)}>
                                  Keep
                                </button>
                              </>
                            ) : (
                              <button type="button" className="button-link danger" onClick={() => setConfirmDelete(link.id)}>
                                Delete
                              </button>
                            )}
                          </div>
                        </>
                      )}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )
        })}
    </div>
  )
}
