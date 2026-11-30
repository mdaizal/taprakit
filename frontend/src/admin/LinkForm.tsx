import { useId, useState, type FormEvent } from 'react'
import { describeError } from '../api'
import { SOCIAL_PLATFORMS, platformName } from '../tracking'
import type { Link, LinkInput, LinkKind } from '../types'

interface Props {
  initial?: Link
  submitLabel: string
  onSubmit: (input: LinkInput) => Promise<void>
  onCancel?: () => void
}

export function LinkForm({ initial, submitLabel, onSubmit, onCancel }: Props) {
  const id = useId()
  const [kind, setKind] = useState<LinkKind>(initial?.kind ?? 'affiliate')
  const [title, setTitle] = useState(initial?.title ?? '')
  const [url, setUrl] = useState(initial?.url ?? '')
  const [platform, setPlatform] = useState(initial?.platform ?? '')
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setSaving(true)
    setError(null)
    try {
      await onSubmit({
        kind,
        title: title.trim() || (kind === 'social' ? platformName(platform) : ''),
        url: url.trim(),
        platform: platform.trim() || null,
        enabled: initial?.enabled ?? true,
      })
      if (!initial) {
        setTitle('')
        setUrl('')
        setPlatform('')
      }
    } catch (e) {
      setError(describeError(e))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="link-form" onSubmit={submit}>
      <fieldset className="kind-choice">
        <legend className="visually-hidden">Type of link</legend>
        <label>
          <input type="radio" name={`${id}-kind`} checked={kind === 'affiliate'} onChange={() => setKind('affiliate')} />
          Affiliate or product link
        </label>
        <label>
          <input
            type="radio"
            name={`${id}-kind`}
            checked={kind === 'social'}
            onChange={() => {
              setKind('social')
              if (!SOCIAL_PLATFORMS.includes(platform as never)) setPlatform('instagram')
            }}
          />
          Social profile
        </label>
      </fieldset>

      {kind === 'social' ? (
        <label className="field">
          <span>Platform</span>
          <select value={platform} onChange={(e) => setPlatform(e.target.value)} required>
            {SOCIAL_PLATFORMS.map((p) => (
              <option key={p} value={p}>
                {platformName(p)}
              </option>
            ))}
          </select>
        </label>
      ) : (
        <label className="field">
          <span>Title</span>
          <input value={title} onChange={(e) => setTitle(e.target.value)} maxLength={100} required placeholder="My favourite running shoes" />
        </label>
      )}

      <label className="field">
        <span>URL</span>
        <input
          type="url"
          value={url}
          onChange={(e) => setUrl(e.target.value)}
          maxLength={2048}
          required
          placeholder={kind === 'social' ? 'https://instagram.com/yourname' : 'https://shop.example.com/item?ref=you'}
        />
      </label>

      {kind === 'affiliate' && (
        <label className="field">
          <span>Shop name (optional)</span>
          <input value={platform} onChange={(e) => setPlatform(e.target.value)} maxLength={30} placeholder="Shopee" />
        </label>
      )}

      {error && (
        <p className="notice notice-error" role="alert">
          {error}
        </p>
      )}

      <div className="form-actions">
        <button type="submit" className="button button-primary" disabled={saving}>
          {saving ? 'Saving…' : submitLabel}
        </button>
        {onCancel && (
          <button type="button" className="button" onClick={onCancel}>
            Cancel
          </button>
        )}
      </div>
    </form>
  )
}
