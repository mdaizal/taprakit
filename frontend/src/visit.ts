import { api } from './api'

// One visit per page load, even when React runs effects twice in development.
let visit: Promise<string | null> | null = null

/** Counts this page load once and resolves to the normalised source (or the raw tag if counting failed). */
export function trackVisitOnce(tag: string | null): Promise<string | null> {
  visit ??= api
    .trackVisit(tag, document.referrer)
    .then((r) => r.source)
    .catch(() => tag)
  return visit
}

export function resetVisitForTests() {
  visit = null
}
