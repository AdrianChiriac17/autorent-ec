# AutoRent Craiova

Online car rental store for Craiova, built for the E-Commerce course (2026–2027). A customer browses car models, filters concrete physical fleet units by equipment and rental dates, saves favourite cars, adds up to three cars with optional extras to a persistent cart, and checks out. Payments run through Stripe Test Mode.

> **Status:** full A1–A12 core + all 5 planned bonuses (B1, B3, B4, B6, B7) implemented — 23-table ERD v3 schema, custom BCrypt/JWT auth & profile, 31-model / 47-car live catalog & global feature filtering, real physical-car wishlist (`/saved`), persistent cart, checkout & immutable order snapshots, PostgreSQL overlap protection (`EX_Reservations_NoOverlap`), Stripe Test Mode Checkout + verified idempotent webhooks, verified post-rental reviews & moderation, Mailtrap SMTP transactional emails, and complete Admin panel.

## Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10), EF Core 10 + Npgsql |
| Database | PostgreSQL 17 on Supabase (or local Docker Compose fallback; Testcontainers PostgreSQL 17 for integration tests) |
| Storage | Supabase Storage (`car-images` bucket) with local disk fallback (`wwwroot/uploads`) |
| Auth | Custom `Users` table, BCrypt password hashing (`BCrypt.Net-Next`), JWT Bearer |
| Frontend | React 19 + TypeScript + Vite + Tailwind CSS v4, React Router |
| Payments | Stripe Test Mode (Checkout Sessions + signed idempotent webhooks) |
| Email | Mailtrap Sandbox SMTP (`System.Net.Mail.SmtpClient`) with `NoOpEmailSender` fallback |
| API Docs | OpenAPI (`/openapi/v1.json`) + interactive Scalar UI (`/scalar/v1`) |
| Tests | xUnit + Testcontainers (backend), Vitest + Testing Library + `oxlint` (frontend) |

## Implemented features (A1–A12 & B1, B3, B4, B6, B7)

- **Catalog, Search & Filtering (A1, A2, B1):** 31 models / 47 concrete cars across 6 brands (`Dacia`, `Renault`, `Volkswagen`, `Skoda`, `Toyota`, `Ford`), paginated up to 24/page, URL-preserved search, brand/price/seats/availability/sort filters, and global `FeatureDefinitionId` car filtering (`Engine`/`Transmission` exclusive, `Comfort`/`Assistance` multi-select).
- **Persistent Cart & Wishlist (A3, B7):** Server-persisted cart (max 3 physical cars per user, concurrency-safe row locking, independent per-day/fixed `ExtraOptions`, server-side pricing) plus real physical-car wishlist (`/saved`, live date availability check, move to cart).
- **Accounts, Checkout, Orders & Payments (A4, A5, A6, A7, A8, A10):** Custom BCrypt + stateless JWT (DB-checked `IsAdmin`/`IsAccountActive` per request), editable profile & billing address (`PUT /api/v1/users/me`), checkout preview & `New/Unpaid` order snapshots, PostgreSQL `EX_Reservations_NoOverlap` exclusion constraint + `PendingPayment` holds, Stripe Test Mode Checkout + signed idempotent webhook settlement, and customer order history/cancellation.
- **Verified Reviews & Transactional Emails (B3, B6):** Customers with `Completed` rentals can submit 1–5 star reviews on `/models/:id`; admins moderate visibility in `/admin/reviews`. Post-commit, failure-safe emails are sent via Mailtrap SMTP on order placement, verified Stripe payment, handover (`Shipped`), and cancellation.
- **Admin Panel & Sales Dashboard (A9, B4):** Team-built admin console (`/admin`) covering live sales KPIs, 8-week revenue chart, upcoming counter handovers/returns, top earning models, order status transitions, fleet/model/image uploads, maintenance blocks, extras, review moderation, and user access control.

## Run it locally

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js 22+](https://nodejs.org), a Supabase project (PostgreSQL 17 + `car-images` Storage bucket) — or [Docker Desktop](https://www.docker.com/products/docker-desktop/) if you want to run PostgreSQL locally or execute backend integration tests.

**Quick start (4 commands):**

```bash
cp .env.example .env                       # fill in ConnectionStrings__AutoRent, Supabase, JWT, Seed, Stripe (and optional Mailtrap)
dotnet run --project backend/AutoRent.Api  # Terminal 1: API on http://localhost:5000 (auto-migrates + seeds in Development)
npm --prefix frontend install              # Terminal 2: install frontend dependencies (first time only)
npm --prefix frontend run dev              # Terminal 2: web app on http://localhost:5173 (proxies /api to :5000)
```

> **Note:** When using Supabase, **Docker Desktop does not need to be running** to start the app. Open **http://localhost:5173** for the web app, **http://localhost:5000/scalar/v1** for interactive API docs, and **http://localhost:5000/openapi/v1.json** for the OpenAPI spec.

<details>
<summary>Optional: run with local Docker PostgreSQL instead of Supabase, or run EF migrations manually</summary>

To use the local PostgreSQL 17 container from `docker-compose.yml` instead of Supabase:
1. Set `POSTGRES_DB=autorent`, `POSTGRES_USER=autorent`, `POSTGRES_PASSWORD=<db-password>`, and `ConnectionStrings__AutoRent=Host=localhost;Port=5432;Database=autorent;Username=autorent;Password=<db-password>` in `.env`.
2. Leave `SUPABASE_URL=` and `SUPABASE_SECRET_KEY=` empty (uploaded images automatically fall back to `backend/AutoRent.Api/wwwroot/uploads/`).
3. Start PostgreSQL with `docker compose up -d`, then run `dotnet run --project backend/AutoRent.Api`.

To apply EF Core migrations without starting the API:

```bash
dotnet tool restore
dotnet ef database update --project backend/AutoRent.Infrastructure --startup-project backend/AutoRent.Api
```

</details>

### Test accounts & seed data (development)

In Development, startup automatically runs pending migrations and `DevelopmentSeeder` idempotently (each table is seeded only if empty; existing data is never overwritten). Passwords for all seeded accounts are **not in the repository** — they come from `Seed__AdminPassword` and `Seed__UserPassword` in `.env` (set before the first run on a fresh database).

| Role | Email | Password | Notes |
|---|---|---|---|
| Admin | `admin@autorent.local` | `Seed__AdminPassword` | Full `/admin` access |
| Customer | `ana.popescu@autorent.local` | `Seed__UserPassword` | Has a `Completed` Duster rental (eligible to test B3 reviews) |
| Customer | `mihai.ionescu@autorent.local` | `Seed__UserPassword` | Has a `Completed` Golf 8 rental (eligible to test B3 reviews) |
| Suspended | `cont.suspendat@autorent.local` | `Seed__UserPassword` | `IsAccountActive = false` (rejected with `403` on login) |

In total, the seed creates **12 user accounts**, **6 brands**, **31 car models** with galleries, **47 physical cars**, **25 feature definitions**, **7 rental extra options**, **3 pickup locations** (Office 0 RON, Airport 50 RON, Delivery 80 RON), plus realistic historical/active demo orders and maintenance blocks.

### Stripe Test Mode (local payments)

Orders become `Paid` **only** through a verified `Stripe-Signature` webhook — never from a browser redirect. Only Test Mode keys (`sk_test_*`) are accepted.

1. In the [Stripe Dashboard](https://dashboard.stripe.com) (Sandbox / Test Mode), copy your secret key (`sk_test_...`) into `.env` as `STRIPE_SECRET_KEY`.
2. Install the [Stripe CLI](https://docs.stripe.com/stripe-cli) (e.g. `winget install Stripe.StripeCLI`), sign in once (`stripe login`), and run a third terminal to forward events to the local API:

```bash
stripe listen --events checkout.session.completed,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed,checkout.session.expired,payment_intent.payment_failed --forward-to http://localhost:5000/api/v1/payments/webhook
```

3. Copy the printed `whsec_...` signing secret into `.env` as `STRIPE_WEBHOOK_SECRET` and restart the API.
4. Test in Stripe Checkout with Stripe's official test cards:
   - **Success:** `4242 4242 4242 4242` (any future expiry + 3-digit CVC) → webhook marks the order `Paid`, confirms the reservation, and sends confirmation email.
   - **Declined:** `4000 0000 0000 0002` → order stays `Unpaid` and the car hold is released.

### Supabase (PostgreSQL & image storage)

1. In your Supabase Dashboard, open **Connect → Session pooler** (port `5432`, IPv4-compatible) and set `ConnectionStrings__AutoRent` in `.env` with `SSL Mode=Require`.
2. In **Project Settings → API Keys**, copy your server-side secret key (`sb_secret_...`) into `SUPABASE_SECRET_KEY` and set `SUPABASE_URL` + `SUPABASE_STORAGE_BUCKET=car-images`.
3. When `SUPABASE_URL` and `SUPABASE_SECRET_KEY` are configured, uploaded car images are stored in the public `car-images` bucket; otherwise the API falls back to `backend/AutoRent.Api/wwwroot/uploads/` (e.g. in CI/tests).
4. Backend integration tests (`dotnet test`) always spin up an isolated Testcontainers PostgreSQL 17 instance and never touch your Supabase database.

### Mailtrap SMTP (transactional emails)

1. In [Mailtrap Email Testing](https://mailtrap.io), open your Inbox → **SMTP Settings** and copy `SMTP_HOST` (`sandbox.smtp.mailtrap.io`), `SMTP_PORT` (`2525`), `SMTP_USERNAME`, and `SMTP_PASSWORD` into `.env`.
2. Emails are sent failure-safely **after** database transactions commit on order placement, verified Stripe payment confirmation, handover (`Shipped`), and order cancellation.
3. If `SMTP_HOST`, `SMTP_USERNAME`, or `SMTP_PASSWORD` are omitted, the API falls back to `NoOpEmailSender` (logs and skips sending without affecting checkout or webhooks).

## Tests & lint

```bash
dotnet test AutoRent.slnx -c Release          # backend: all unit + integration tests (needs Docker Desktop running)
dotnet test tests/AutoRent.UnitTests          # backend unit tests only (no Docker required)
npm --prefix frontend run lint                # frontend: oxlint
npm --prefix frontend test                    # frontend: Vitest + Testing Library
npm --prefix frontend run build               # frontend: TypeScript check + production bundle
```

The backend integration tests start their own PostgreSQL 17 container via Testcontainers, so they never touch your Supabase or local database. GitHub Actions runs all backend and frontend checks on every pull request.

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
- [Implemented API](docs/api.md): routes, access levels, DTO shapes and error codes
- [Database schema (ERD v3)](docs/AutoRent_ERD_v3.mmd), also available [as an image](docs/AutoRent_ERD_v3.svg)

## Configuration

All settings come from `.env` (never committed) or environment variables. See [`.env.example`](.env.example). The JWT signing key must be at least 32 characters; the API refuses to start otherwise.

## AI tools used

Declared as required by the course rules.

| Tool | Used for |
|---|---|
| Claude Code (Anthropic) | Repository restructuring, scaffolding, backend and frontend implementation, tests |
| Google Antigravity (Gemini) | Planning, wishlist (B7), verified reviews (B3), Mailtrap SMTP emails (B6), responsive/security polish, documentation & verification |

## Team

Aurel Mihai Cristian · Bulai Denis Mihail · Chiriac Adrian Florin
