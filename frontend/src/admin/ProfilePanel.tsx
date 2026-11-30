import { useEffect, useState, type FormEvent } from 'react'
import { api, describeError } from '../api'
import type { Profile } from '../types'

export function ProfilePanel() {
  const [profile, setProfile] = useState<Profile | null>(null)
  const [status, setStatus] = useState<{ ok: boolean; text: string } | null>(null)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    api.profile().then(setProfile, (e) => setStatus({ ok: false, text: describeError(e) }))
  }, [])

  if (!profile) return status ? <p className="notice notice-error">{status.text}</p> : <p className="muted">Loading profile…</p>

  const update = (patch: Partial<Profile>) => {
    setProfile({ ...profile, ...patch })
    setStatus(null)
  }

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (!profile) return
    setSaving(true)
    try {
      setProfile(await api.updateProfile({ ...profile, avatarUrl: profile.avatarUrl?.trim() || null }))
      setStatus({ ok: true, text: 'Profile saved.' })
    } catch (e) {
      setStatus({ ok: false, text: describeError(e) })
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="block stack" onSubmit={submit}>
      <label className="field">
        <span>Name</span>
        <input value={profile.displayName} onChange={(e) => update({ displayName: e.target.value })} maxLength={60} required />
      </label>
      <label className="field">
        <span>Bio</span>
        <textarea value={profile.bio} onChange={(e) => update({ bio: e.target.value })} maxLength={300} rows={3} />
        <small className="muted">{300 - profile.bio.length} characters left</small>
      </label>
      <label className="field">
        <span>Photo URL (optional)</span>
        <input type="url" value={profile.avatarUrl ?? ''} onChange={(e) => update({ avatarUrl: e.target.value })} placeholder="https://…/me.jpg" />
      </label>
      {status && (
        <p className={status.ok ? 'notice' : 'notice notice-error'} role="status">
          {status.text}
        </p>
      )}
      <div className="form-actions">
        <button type="submit" className="button button-primary" disabled={saving}>
          {saving ? 'Saving…' : 'Save profile'}
        </button>
      </div>
    </form>
  )
}
