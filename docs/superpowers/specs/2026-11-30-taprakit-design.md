# Taprakit — lightweight link-in-bio page with per-platform tracking

## Context
The user wants a simple Linktree-style site: one public page with their social media links and affiliate links. They add affiliate links themselves and can enable or disable each one. They will put the site URL in each social profile, so the site must report **which social platform** each visit and click came from. They are the only admin and log in with Google. Build and run locally first. AWS deployment is a later, separate phase.

Repo `C:\aws\taprakit` is empty (git initialised, no commits). Toolchain: .NET SDK 10.0.404, Node v26.

### Decisions made with the user
- Tracking: **social platform only** (no geo/IP data stored)
- Users: **single owner**
- Database: **DynamoDB** (DynamoDB Local in Docker now, DynamoDB on AWS later)
- Login: **Google sign-in built into ASP.NET Core**, only the owner's email allowed
- Stack: .NET backend, React + TypeScript frontend

### Prerequisites / skills
- **Backend skill (Code with Mukesh repo) is NOT installed.** Ask the user to install it before backend work starts, then load it and follow its conventions (project structure, validation, error handling, logging) where they fit this design.
- Load `frontend-design:frontend-design` before writing any UI. Load `dataviz` before the stats chart.
- Docker Desktop is needed for DynamoDB Local. Verify it is installed at the start.
- The user creates a Google OAuth client (Google Cloud Console → Credentials → Web app). Local redirect URI: `https://localhost:5001/signin-google`. Store the client ID and secret with `dotnet user-secrets`, never in git.
- After approval: commit this design as `docs/superpowers/specs/2026-11-30-taprakit-design.md`, then run superpowers:writing-plans for the task breakdown.

## Approaches considered
- DB: **DynamoDB (chosen)**: near-zero cost and serverless-friendly. Postgres/RDS: ~$15–25/mo when idle. SQLite: would have to be replaced before AWS.
- Auth: **Google OIDC in .NET (chosen)**: works the same locally and on AWS. Cognito: easier to add more SSO providers later, but needs AWS resources during local dev. The auth code sits behind one module, so switching to Cognito later stays possible.

## Architecture
```
taprakit/
  backend/Taprakit.Api/        ASP.NET Core (.NET 10) Minimal API
  backend/Taprakit.Api.Tests/  xUnit + WebApplicationFactory
  frontend/                    Vite + React + TypeScript
  docker-compose.yml           amazon/dynamodb-local
```
Locally, the Vite dev server proxies `/api`, `/auth`, `/signin-google` and `/r` to the API. Everything is same-origin, so the auth cookie works without CORS. On AWS, CloudFront will route the same paths, so the setup stays the same.

### Data model: single DynamoDB table `taprakit`
| PK | SK | Attributes |
|---|---|---|
| `PROFILE` | `PROFILE` | displayName, bio, avatarUrl |
| `LINK` | `LINK#{id}` | id, kind (`social`\|`affiliate`), title, url, icon/platform, enabled, sortOrder, createdAt, updatedAt |
| `STAT#{yyyy-MM-dd}` | `VISIT#{src}` | count (atomic `ADD`) |
| `STAT#{yyyy-MM-dd}` | `CLICK#{linkId}#{src}` | count (atomic `ADD`) |

Stats for a date range = one Query per day partition (fine for a single user; ≤ 90 days).

### Source tracking
- Each platform gets its own tagged URL: `https://site/?src=instagram`, `?src=tiktok`, `youtube`, `facebook`, `x`, `threads`, `linkedin`. The admin page has a "Your tracking links" panel with copy buttons.
- `src` is normalised against an allowlist. If it is missing, the server guesses from the `Referer` header. If that fails too, `direct`. Unknown values become `other`.
- **Visit:** the frontend sends `POST /api/track/visit {src}` after the page renders. Social apps send link-preview crawlers that don't run JS, so doing it in JS keeps those out of the visit counts.
- **Click:** each link points to `/r/{linkId}?src=…`. The server increments the counter and returns a 302 to the target URL, so clicks are counted even without JS. It ignores known bot user-agents (facebookexternalhit, Twitterbot, etc.). It only redirects to stored URLs, so it can't be abused as an open redirect.

### API
Public:
- `GET /api/public/page`: profile + enabled links in sort order, grouped by kind
- `POST /api/track/visit`
- `GET /r/{linkId}`: count, then redirect. Disabled or missing link → 404.

Auth:
- `GET /auth/login`: Google challenge
- `POST /auth/logout`
- `GET /auth/me`

Admin (policy `Owner`: authenticated and email in config `Auth:AllowedEmails`):
- `GET/POST /api/admin/links`, `PUT/DELETE /api/admin/links/{id}`
- `PATCH /api/admin/links/{id}/enabled`
- `PUT /api/admin/links/order`
- `GET/PUT /api/admin/profile`
- `GET /api/admin/stats?from=&to=`: totals by source, clicks per link per source, daily series

Security:
- Cookie auth: HttpOnly, Secure, SameSite=Lax
- Admin mutations require an `X-Requested-With` header (CSRF defence alongside SameSite)
- URLs must be validated as `http(s)` before saving
- Request validation: titles ≤ 100 characters, URLs ≤ 2048

### Frontend
- `/`: public page with avatar, name and bio, a social icon row, and affiliate link buttons. Mobile-first, fast, no heavy UI library.
- `/admin`: sign-in gate. Sections:
  - links list with add/edit form, enable toggle, delete and reorder (up/down buttons)
  - profile editor
  - tracking-links panel
  - stats: date range, visits by platform, clicks per link × platform
- Small `api.ts` fetch wrapper (credentials included, adds the CSRF header). React Router for the two routes.

## Build phases
1. Scaffold: solution, Vite app, docker-compose, `.gitignore`, README with run steps.
2. Backend data layer: DynamoDB repository (AWSSDK.DynamoDBv2) and a table-bootstrap at startup for local dev only.
3. Public endpoints and tracking: source normaliser, redirect, bot filter.
4. Google auth and the Owner policy.
5. Admin endpoints: links, profile, stats.
6. Frontend public page (frontend-design skill).
7. Frontend admin page and stats (dataviz skill).
8. Out of scope for this plan: AWS deployment. Planned later as S3+CloudFront for the SPA, ASP.NET Core on Lambda in the project's selected Region, and on-demand DynamoDB. Before that phase: confirm the Region in AWS Settings, run `aws freetier get-account-plan-state`, and reconnect the AWS docs MCP.

## Verification
- `docker compose up -d`, then `dotnet test`. Integration tests run against DynamoDB Local and cover:
  - CRUD
  - toggling hides a link from the public page
  - `/r/{id}?src=instagram` increments `CLICK#id#instagram` and returns 302
  - a bot user-agent is not counted
  - unknown `src` is counted as `other`
  - admin endpoints return 401/403 for anonymous or wrong-email users
- `npm run test` (Vitest + React Testing Library) for the source-link builder and the components.
- Manual end-to-end check:
  1. `dotnet run` + `npm run dev`
  2. Sign in with Google at `/admin`, add an affiliate link, disable or enable it, and check the public page.
  3. Open `/?src=tiktok`, click a link, and confirm the stats show TikTok for both the visit and the click.
