import { useState } from 'react'
import { PlatformIcon } from '../components/PlatformIcon'
import { PLATFORMS, platformName, taggedPageUrl } from '../tracking'

export function SharePanel() {
  const [copied, setCopied] = useState<string | null>(null)
  const origin = window.location.origin

  async function copy(platform: string, url: string) {
    await navigator.clipboard.writeText(url)
    setCopied(platform)
    window.setTimeout(() => setCopied((c) => (c === platform ? null : c)), 2000)
  }

  return (
    <div className="block stack">
      <p className="muted">
        Put each link in that platform's bio. Visits and clicks from it are then counted under that platform in Stats.
      </p>
      <ul className="share-list">
        {PLATFORMS.map((platform) => {
          const url = taggedPageUrl(origin, platform)
          return (
            <li key={platform} className="share-row">
              <PlatformIcon platform={platform} size={18} />
              <span className="share-name">{platformName(platform)}</span>
              <code className="share-url">{url}</code>
              <button type="button" className="button" onClick={() => copy(platform, url)}>
                {copied === platform ? 'Copied' : 'Copy'}
              </button>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
