# AutoRent Craiova

Online car rental store for Craiova, built for the E-Commerce course (2026–2027). A customer browses car models, picks a specific car for a date interval, adds optional extras and checks out. Payments run through Stripe Test Mode.

> **Status:** full A1–A12 core + B1/B4/B7 implemented — full ERD v3 schema, auth/account, live 31-model / 47-car catalog & car configuration filters, real wishlist (`/saved`), persistent cart, checkout & immutable order snapshots, PostgreSQL overlap protection (`EX_Reservations_NoOverlap`), Stripe Test Mode Checkout + verified idempotent webhooks, and complete Admin panel (dashboard, orders, fleet, maintenance, extras, users). Remaining bonus scope: B3 (post-rental reviews) and B6 (Mailtrap emails).

## Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10), EF Core 10 + Npgsql |
| Database | PostgreSQL 17 on Supabase (Testcontainers PostgreSQL 17 for automated tests) |
| Storage | Supabase Storage (`car-images` bucket) with local disk fallback (`wwwroot/uploads`) |
| Auth | Custom users, BCrypt password hashing, JWT Bearer |
| Frontend | React 19 + TypeScript + Vite + Tailwind CSS, React Router |
| Payments | Stripe Test Mode (Checkout Sessions + signed webhooks) |
| Tests | xUnit + Testcontainers (backend), Vitest + Testing Library (frontend) |

## Run it locally

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js 22+](https://nodejs.org), a Supabase project (PostgreSQL 17 + `car-images` Storage bucket), and [Docker Desktop](https://www.docker.com/products/docker-desktop/) *(only needed for running backend integration tests)*.

```bash
cp .env.example .env                       # fill in Supabase, JWT, Seed and Stripe Test Mode values
dotnet run --project backend/AutoRent.Api  # API on http://localhost:5000 (applies migrations + seed)
npm --prefix frontend install
npm --prefix frontend run dev              # web app on http://localhost:5173
```

Open http://localhost:5173 (and http://localhost:5000/scalar/v1 for the interactive API docs in Development). In Development the API applies pending migrations and the seed on startup. Neither step deletes any data.

To apply migrations without starting the API:

```bash
dotnet tool restore
dotnet ef database update --project backend/AutoRent.Infrastructure --startup-project backend/AutoRent.Api
```

### Test accounts (development seed)

The seed creates three accounts. Their passwords are **not in the repository**: they come from your `.env`.

| Role | Email | Password |
|---|---|---|
| Admin | `admin@autorent.local` | value of `Seed__AdminPassword` |
| Customer | `ana.popescu@autorent.local` | value of `Seed__UserPassword` |
| Customer | `mihai.ionescu@autorent.local` | value of `Seed__UserPassword` |

Set both values in `.env` before the first start. The accounts are created only when the `Users` table is empty, so changing `.env` later does not change existing passwords.

The seed also adds 10 brands, 32 car models with galleries, concrete cars with their installed features, rental extras and 3 pickup locations.

### Stripe Test Mode (local payments)

Orders become `Paid` **only** through a verified `Stripe-Signature` webhook — never from a browser redirect. Only Test Mode keys (`sk_test_*`) are accepted.

1. In the [Stripe Dashboard](https://dashboard.stripe.com) (Sandbox / Test Mode), copy your secret key (`sk_test_...`) into `.env` as `STRIPE_SECRET_KEY`.
2. Install the [Stripe CLI](https://docs.stripe.com/stripe-cli) (e.g. `winget install Stripe.StripeCLI`), sign in once (`stripe login`), and forward the payment events to the local API:

```bash
stripe listen \
  --events checkout.session.completed,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed,checkout.session.expired,payment_intent.payment_failed \
  --forward-to http://localhost:5000/api/v1/payments/webhook
```

3. Copy the printed `whsec_...` signing secret into `.env` as `STRIPE_WEBHOOK_SECRET` and restart the API.
4. Test in Stripe Checkout with Stripe's official test cards:
   - **Success:** `4242 4242 4242 4242` (any future expiry + 3-digit CVC) → webhook marks the order `Paid` and confirms the reservation.
   - **Declined:** `4000 0000 0000 0002` → order stays `Unpaid` and the car hold is released.

### Supabase (PostgreSQL & image storage)

1. In your Supabase Dashboard, open **Connect → Session pooler** (port `5432`, IPv4-compatible) and set `ConnectionStrings__AutoRent` in `.env` with `SSL Mode=Require`.
2. In **Project Settings → API Keys**, copy your server-side secret key (`sb_secret_...`) into `SUPABASE_SECRET_KEY` and set `SUPABASE_URL` + `SUPABASE_STORAGE_BUCKET=car-images`.
3. When `SUPABASE_URL` and `SUPABASE_SECRET_KEY` are configured, uploaded car images are stored in the public `car-images` bucket; otherwise the API falls back to `backend/AutoRent.Api/wwwroot/uploads/` (e.g. in CI/tests).
4. Backend integration tests (`dotnet test`) always spin up an isolated Testcontainers PostgreSQL 17 instance and never touch your Supabase database.

## Tests

```bash
dotnet test                    # backend: unit + integration (needs Docker running)
npm --prefix frontend test     # frontend
```

The backend integration tests start their own PostgreSQL 17 container, so they never touch your local database. GitHub Actions runs both suites on every pull request.

## Repository layout

```text
backend/    AutoRent.Api · AutoRent.Application · AutoRent.Domain · AutoRent.Infrastructure
frontend/   React app, organised by feature (src/features/*)
tests/      AutoRent.UnitTests · AutoRent.IntegrationTests
docs/       Development specification, ERD v3 and the implemented API
OLD/        The legacy ASP.NET MVC + SQLite app, kept for reference only
```

## Documentation

- [Development specification](docs/DEVELOPMENT_SPEC.md): architecture, rules, API conventions, A1–A12 mapping
- [Implemented API](docs/api.md): routes, access levels and error codes
- [Database schema (ERD v3)](docs/AutoRent_ERD_v3.mmd), also available [as an image](docs/AutoRent_ERD_v3.svg)

## Configuration

All settings come from `.env` (never committed) or environment variables. See [`.env.example`](.env.example). The JWT signing key must be at least 32 characters; the API refuses to start otherwise.

## AI tools used

Declared as required by the course rules.

| Tool | Used for |
|---|---|
| Claude Code (Anthropic) | Repository restructuring, scaffolding, backend and frontend implementation, tests |
| Google Antigravity (Gemini) | Planning, wishlist implementation, responsive/security polish, documentation & verification |

## Team

Aurel Mihai Cristian · Bulai Denis Mihail · Chiriac Adrian Florin
