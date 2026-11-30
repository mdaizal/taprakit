import { useEffect, useState } from 'react'
import { api, describeError } from '../api'
import { platformName } from '../tracking'
import type { DailyStats, SourceCount, Stats } from '../types'

const RANGES = [7, 30, 90] as const

const isoDay = (date: Date) => date.toISOString().slice(0, 10)

/** Last n UTC days, today included. Counters are bucketed by UTC day on the server. */
function range(days: number) {
  const to = new Date()
  const from = new Date(to)
  from.setUTCDate(from.getUTCDate() - (days - 1))
  return { from: isoDay(from), to: isoDay(to) }
}

const number = new Intl.NumberFormat()
const shortDate = new Intl.DateTimeFormat(undefined, { day: 'numeric', month: 'short', timeZone: 'UTC' })

export function StatsPanel() {
  const [days, setDays] = useState<(typeof RANGES)[number]>(30)
  const [stats, setStats] = useState<Stats | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const { from, to } = range(days)
    let current = true
    api.stats(from, to).then(
      (s) => {
        if (!current) return
        setStats(s)
        setError(null)
      },
      (e) => current && setError(describeError(e)),
    )
    return () => {
      current = false
    }
  }, [days])

  return (
    <div className="stack">
      <div className="filters">
        <label className="field field-inline">
          <span>Period</span>
          <select value={days} onChange={(e) => setDays(Number(e.target.value) as (typeof RANGES)[number])}>
            {RANGES.map((d) => (
              <option key={d} value={d}>
                Last {d} days
              </option>
            ))}
          </select>
        </label>
      </div>

      {error && (
        <p className="notice notice-error" role="alert">
          {error}
        </p>
      )}
      {!stats && !error && <p className="muted">Loading stats…</p>}

      {stats && (
        <>
          <div className="tiles">
            <div className="tile">
              <p className="tile-value">{number.format(stats.totalVisits)}</p>
              <p className="tile-label">Page visits</p>
            </div>
            <div className="tile">
              <p className="tile-value">{number.format(stats.totalClicks)}</p>
              <p className="tile-label">Link clicks</p>
            </div>
          </div>

          <div className="block">
            <h2 className="block-title">Visits by platform</h2>
            {stats.visitsBySource.length === 0 ? (
              <p className="muted">No visits in this period. Share your tagged links from the Share links tab.</p>
            ) : (
              <SourceBars counts={stats.visitsBySource} />
            )}
          </div>

          <div className="block">
            <h2 className="block-title">Visits per day</h2>
            <DailyColumns daily={stats.daily} />
          </div>

          <div className="block">
            <h2 className="block-title">Clicks by link</h2>
            {stats.links.length === 0 ? (
              <p className="muted">No link clicks in this period.</p>
            ) : (
              <table className="stats-table">
                <thead>
                  <tr>
                    <th scope="col">Link</th>
                    <th scope="col" className="num">
                      Clicks
                    </th>
                    <th scope="col">Where they came from</th>
                  </tr>
                </thead>
                <tbody>
                  {stats.links.map((link) => (
                    <tr key={link.linkId}>
                      <td>{link.title}</td>
                      <td className="num">{number.format(link.clicks)}</td>
                      <td className="muted">
                        {link.bySource.map((s) => `${platformName(s.source)} ${number.format(s.count)}`).join(', ')}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </>
      )}
    </div>
  )
}

/** Ranked horizontal bars, one hue, values labelled directly. */
function SourceBars({ counts }: { counts: SourceCount[] }) {
  const max = Math.max(...counts.map((c) => c.count))
  return (
    <ul className="bars">
      {counts.map((c) => (
        <li key={c.source} className="bar-row">
          <span className="bar-label">{platformName(c.source)}</span>
          <span className="bar-track">
            <span className="bar" style={{ width: `${(c.count / max) * 100}%` }} />
          </span>
          <span className="bar-value">{number.format(c.count)}</span>
        </li>
      ))}
    </ul>
  )
}

/** Daily visits as thin columns with a hover/focus tooltip. */
function DailyColumns({ daily }: { daily: DailyStats[] }) {
  const [active, setActive] = useState<number | null>(null)
  const max = Math.max(1, ...daily.map((d) => d.visits))
  const shown = active === null ? null : daily[active]

  return (
    <div className="columns-wrap">
      <p className="columns-readout" aria-live="polite">
        {shown
          ? `${shortDate.format(new Date(shown.date))}: ${number.format(shown.visits)} visits, ${number.format(shown.clicks)} clicks`
          : `Peak: ${number.format(max)} visits in a day`}
      </p>
      <div className="columns" onMouseLeave={() => setActive(null)}>
        {daily.map((d, i) => (
          <button
            key={d.date}
            type="button"
            className={active === i ? 'column is-active' : 'column'}
            aria-label={`${shortDate.format(new Date(d.date))}: ${d.visits} visits, ${d.clicks} clicks`}
            onMouseEnter={() => setActive(i)}
            onFocus={() => setActive(i)}
            onBlur={() => setActive(null)}
          >
            <span className="column-bar" style={{ height: `${(d.visits / max) * 100}%` }} />
          </button>
        ))}
      </div>
      <div className="columns-axis muted">
        <span>{shortDate.format(new Date(daily[0].date))}</span>
        <span>{shortDate.format(new Date(daily[daily.length - 1].date))}</span>
      </div>
    </div>
  )
}
