# Taprakit

A lightweight link-in-bio page. It shows your social profiles and affiliate links, and counts visits and clicks by the **social platform** they came from. You are the only admin and sign in with Google.

- `backend/`: ASP.NET Core (.NET 10) Minimal API with DynamoDB
- `frontend/`: React + TypeScript (Vite)
- `docs/superpowers/specs/2026-11-30-taprakit-design.md`: the design

## How tracking works

Put a different link in each platform's bio, e.g. `https://your-site/?src=instagram` and `?src=tiktok`. The admin page's **Share links** tab lists them with copy buttons.

- **Visits** are counted by the page's JavaScript after it loads, so link-preview crawlers aren't counted.
- **Clicks** go through `/r/{linkId}?src=…`, which counts the click and then redirects to the link's URL.
- Without a tag, the source is guessed from the referrer. Unknown sites count as `other`, and no referrer at all counts as `direct`.
- Counters are kept per UTC day. No IP addresses or personal data are stored.

## Run locally

Prerequisites: .NET 10 SDK, Node 22+, Docker Desktop.

1. **Trust the HTTPS dev certificate** (one time): `dotnet dev-certs https --trust`

2. **Google sign-in** (one time). In Google Cloud Console → APIs & Services → Credentials, create an OAuth client of type *Web application* with this redirect URI: `https://localhost:5001/signin-google`. Then run:
   ```
   cd backend/src/Taprakit.Api
   dotnet user-secrets set "Authentication:Google:ClientId" "<client id>"
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<client secret>"
   dotnet user-secrets set "Auth:AllowedEmails:0" "<your gmail address>"
   ```
   Without these, the public page still works but `/auth/login` explains what's missing.

3. **Start everything** (three terminals):
   ```
   docker compose up -d                                   # DynamoDB Local on :8000 (data kept in a volume)
   dotnet run --project backend/src/Taprakit.Api          # API on https://localhost:5001
   cd frontend && npm install && npm run dev              # site on http://localhost:5173
   ```

4. Open http://localhost:5173/admin, sign in, and add links. Then open http://localhost:5173/?src=tiktok, click a link, and check **Stats**.

## Tests

```
cd backend && dotnet test     # needs Docker: starts its own DynamoDB Local container
cd frontend && npm test
```

## API

| Method | Path | Who |
|---|---|---|
| GET | `/api/public/page` | anyone |
| POST | `/api/track/visit` | anyone (rate limited) |
| GET | `/r/{id}?src=` | anyone: counts, then redirects |
| GET | `/auth/login?returnUrl=/admin` / POST `/auth/logout` / GET `/auth/me` | — |
| GET, POST | `/api/admin/links` | owner |
| PUT, DELETE | `/api/admin/links/{id}` | owner |
| PATCH | `/api/admin/links/{id}/enabled` | owner |
| PUT | `/api/admin/links/order` | owner |
| GET, PUT | `/api/admin/profile` | owner |
| GET | `/api/admin/stats?from=&to=` | owner (max 90 days) |

Admin requests that change data must send `X-Requested-With: taprakit`; the React app does this for you. The OpenAPI document is at `https://localhost:5001/openapi/v1.json` in development.

## Before deploying to AWS (next phase)

- The planned setup: S3 + CloudFront for the site, the API on Lambda in your project's selected Region, and an on-demand DynamoDB table. CloudFront routes `/api`, `/auth`, `/signin-google` and `/r` to the API, so everything stays on one origin.
- Confirm your Region in AWS Settings → View all projects → Overview → Additional info → Region.
- Add `https://<your-domain>/signin-google` to the Google OAuth client.
- Behind CloudFront, enable forwarded headers so the rate limiter sees real client IPs.
