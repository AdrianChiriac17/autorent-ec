# AutoRent API — implemented endpoints

Base URL: `/api/v1`. JSON uses camelCase. Timestamps are ISO 8601 UTC. In Development, the OpenAPI document is served at `/openapi/v1.json` and the interactive Scalar API UI is at `/scalar/v1`.

This file lists only the routes that exist in the code. The full planned route list is in [DEVELOPMENT_SPEC.md §6](DEVELOPMENT_SPEC.md#6-api-conventions-and-proposed-endpoints).

## Authentication

Send the access token as `Authorization: Bearer <token>`. Tokens are JWTs that last 30 minutes and carry only the user's identity. Admin rights and account suspension are **checked against the database on every request**, so demoting or suspending a user takes effect immediately, even for tokens that have not expired yet.

## Endpoints

### Auth, Account, Cart, Checkout, Orders & Admin

| Method | Route | Access | Success | Description |
|---|---|---|---|---|
| `POST` | `/auth/register` | Public, rate-limited | `201` `AuthResponse` | Create an account and log in. |
| `POST` | `/auth/login` | Public, rate-limited | `200` `AuthResponse` | Log in with email and password. |
| `POST` | `/auth/logout` | Active user | `204` | Ends the session on the client. Tokens are stateless, so the client must discard the token; it stays valid until it expires. |
| `GET` | `/auth/me` | Active user | `200` `UserProfile` | The current user's profile. |
| `PUT` | `/users/me` | Active user | `200` `UserProfile` | Update the current user's name, phone, embedded address, and optionally password. |
| `GET` | `/admin/dashboard` | Admin | `200` `AdminDashboardDto` | Live sales, fleet, counter handovers/returns (next 7 days), 8-week revenue breakdown, and top earning models. |
| `GET` | `/admin/users?page=1&pageSize=20&search=` | Admin | `200` `PagedResult<AdminUser>` | List users, optionally filtered by name or email. `pageSize` is at most 100. |
| `PATCH` | `/admin/users/{id}` | Admin | `200` `AdminUser` | Body `{ "isAdmin"?: bool, "isAccountActive"?: bool }`. An admin cannot demote or suspend themselves. |
| `GET` | `/admin/orders?page=1&pageSize=20&status=&search=` | Admin | `200` `PagedResult<AdminOrderSummaryDto>` | List all orders with status filter and search by order number, customer name/email, or car license plate (`pageSize` ≤ 50). |
| `PATCH` | `/admin/orders/{id}/status` | Admin | `200` `AdminOrderSummaryDto` | Body `{ "status": "Shipped" \| "Delivered" \| "Cancelled" }`. Enforces legal transitions (`Paid → Shipped` sets reservation `Active`, `Shipped → Delivered` sets `Completed`, `New/Paid → Cancelled` releases holds). Never allows manually marking an order `Paid`. |
| `GET` / `POST` | `/admin/car-brands` | Admin | `200` / `201` `AdminCarBrandDto` | List all brands (with model counts) or create a new brand. |
| `GET` / `POST` | `/admin/car-models` | Admin | `200` / `201` `AdminCarModelDto` | List all models (including inactive) with images & model-priced `CarFeatures`, or create a model. |
| `PUT` | `/admin/car-models/{id}` | Admin | `200` `AdminCarModelDto` | Update model metadata and sync model `CarFeatures` (blocks removing features currently fitted on cars). |
| `PATCH` | `/admin/car-models/{id}/active` | Admin | `200` `AdminCarModelDto` | Toggle model visibility in the public catalog (`isActive`). |
| `POST` | `/admin/car-models/{id}/images` | Admin | `201` `AdminCarModelImageDto` | `multipart/form-data` (`file`, optional `isPrimary`). Validates JPEG/PNG/WebP via magic bytes (≤ 5 MB) and uploads to Supabase Storage (or local fallback). |
| `PATCH` / `DELETE` | `/admin/car-models/{id}/images/{imageId}[/primary]` | Admin | `200` / `204` | Promote an image to primary or delete it (promoting next image and removing object from storage). |
| `GET` / `POST` / `PUT` | `/admin/cars[/{id}]` | Admin | `200` / `201` `AdminCarDto` | List/create/update concrete physical cars, enforcing unique VIN/plate and `UniquePerCar` feature exclusivity. |
| `PATCH` | `/admin/cars/{id}/status` | Admin | `200` `AdminCarDto` | Quick status transition (`Available`, `InMaintenance`, `Retired`). |
| `GET` / `POST` / `DELETE` | `/admin/cars/{carId}/maintenance-blocks[/{blockId}]` | Admin | `200` / `201` / `204` | Manage maintenance windows per car (blocks overlap with `Confirmed`/`Active` reservations). |
| `GET` / `POST` / `PUT` | `/admin/extra-options[/{id}]` | Admin | `200` / `201` `AdminExtraOptionDto` | Manage global rental add-ons (`Fixed` / `PerDay`, active toggle). |
| `GET` | `/admin/reviews?page=1&pageSize=20&isHidden=&search=` | Admin | `200` `PagedResult<AdminReviewDto>` | List customer reviews with visibility filter and search (`pageSize` ≤ 50). |
| `PATCH` | `/admin/reviews/{id}/visibility` | Admin | `200` `AdminReviewDto` | Body `{ "isHidden": bool }`. Hides or restores a customer review on the public model page. |
| `GET` | `/cart` | Active user | `200` `Cart` | Persistent cart with server-recalculated totals, availability flags, and active `availableExtraOptions`. |
| `POST` | `/cart/items` | Active user | `201` `Cart` | Add one concrete `carId` + `[startDate, endDate)` + optional `extraOptionIds`. Max 3 items per cart. |
| `PUT` | `/cart/items/{id}` | Owner | `200` `Cart` | Update rental dates and/or selected `extraOptionIds` on a cart item. |
| `DELETE` | `/cart/items/{id}` | Owner | `204` | Remove a cart item. |
| `GET` | `/wishlist?startDate=&endDate=` | Active user | `200` `WishlistItemDto[]` | Saved individual physical cars for the current user, with live daily rate and availability for optional `[startDate, endDate)`. |
| `POST` | `/wishlist` | Active user | `201` `WishlistItemDto` | Body `{ "carId": number }`. Idempotently saves a concrete car (never reserves or holds the car). |
| `DELETE` | `/wishlist/{carId}` | Active user | `204` | Removes a car from the current user's wishlist (idempotent). |
| `GET` | `/pickup-locations` | Public | `200` `PickupLocation[]` | Active pick-up/delivery options and their fees (ordered by fee). |
| `POST` | `/checkout/preview` | Active user | `200` `CheckoutPreview` | Server-side recalculation of cart + selected `pickupLocationId`. |
| `POST` | `/checkout/orders` | Active user | `201` `OrderDetail` | Re-validates cart & creates a `New`/`Unpaid` order with immutable price/feature/extra/address snapshots, then clears the cart. |
| `GET` | `/orders?page=1&pageSize=20&status=` | Active user | `200` `PagedResult<OrderSummary>` | The current user's order history, newest first (`pageSize` ≤ 50). |
| `GET` | `/orders/{id}` | Owner or Admin | `200` `OrderDetail` | Full order details with immutable price snapshots. |
| `GET` | `/orders/by-number/{orderNumber}` | Owner or Admin | `200` `OrderDetail` | Same as above, addressed by `OrderNumber` (e.g. `AR-2026-123456`). |
| `POST` | `/orders/{id}/cancel` | Owner or Admin | `200` `OrderDetail` | Cancels a `New` or `Paid` order and releases any pending/confirmed reservation. |
| `POST` | `/payments/checkout` | Owner | `200` `StartPaymentCheckoutResponse` | Creates bounded `PendingPayment` holds and opens a Stripe Test Mode Checkout session for an `Unpaid` order. |
| `POST` | `/payments/webhook` | Public (Stripe-signed) | `200` `{ received: true }` | Verifies `Stripe-Signature` over the raw payload, enforces `StripeEventId` idempotency, confirms or releases holds, and transitions the order to `Paid`. |

"Active user" means a valid token whose account is not suspended (`IsAccountActive = true`).

### Catalog & Fleet (Read-Only)

| Method | Route | Access | Success | Description |
|---|---|---|---|---|
| `GET` | `/car-brands` | Public | `200` `CarBrandDto[]` | Active brands with active model counts. |
| `GET` | `/car-models` | Public | `200` `PagedResult<CarModelSummaryDto>` | Paginated models (`pageSize` 1–24, default 12). Supports `search`, `brandId`, `minPrice`, `maxPrice`, `seats`, `startDate`, `endDate`, `onlyAvailable`, `featureIds` (comma-separated or repeated), and `sort` (`nameAsc`, `priceAsc`, `priceDesc`, `newest`). |
| `GET` | `/car-models/{id}` | Public | `200` `CarModelDetailDto` | Model details, ordered `CarModelImages` (`SortOrder`, `IsPrimary`), model-priced `CarFeatures`, availability count for optional `[startDate, endDate)`, and review aggregates. |
| `GET` | `/car-models/{id}/reviews?page=1&pageSize=10` | Public (optional auth) | `200` `ModelReviewsDto` | Paginated visible (`isHidden = false`) reviews for a model, average rating, and caller eligibility (`canReview`, `hasReviewed`). |
| `POST` | `/car-models/{id}/reviews` | Active user | `201` `ReviewDto` | Submit a 1–5 star review + optional comment for a model. Requires a `Completed` reservation for that model and allows at most 1 review per user/model. |
| `GET` | `/feature-definitions` | Public | `200` `FeatureDefinitionDto[]` | Global feature definitions grouped by `FeatureGroup` (`Engine`, `Transmission`, `Comfort`, `Assistance`) with `uniquePerCar` flags. |
| `GET` | `/cars` | Public | `200` `CarSummaryDto[]` | Concrete cars filtered by optional `carModelId`, global `featureIds` (AND semantics; rejects >1 selection in a `uniquePerCar` group with `400`), optional `[startDate, endDate)` (returns `isAvailable` per car), and `onlyAvailable`. |
| `GET` | `/cars/{id}` | Public | `200` `CarDetailDto` | Concrete car configuration, VIN, plate, ordered model gallery, calculated `dailyRate`, and availability for optional `[startDate, endDate)`. |
| `GET` | `/cars/by-plate/{plate}` | Public | `200` `CarDetailDto` | Same as above, addressed by normalized license plate (e.g. `dj-02-arc` or `DJ-02-ARC`). |
| `GET` | `/extra-options` | Public | `200` `ExtraOptionDto[]` | Active global rental add-ons (`Fixed` or `PerDay`). |

### Shapes

```jsonc
// AuthResponse
{ "accessToken": "eyJ…", "expiresAt": "2026-11-20T10:30:00+00:00", "user": UserProfile }

// UserProfile
{ "id": 1, "email": "admin@autorent.local", "fullName": "AutoRent Admin", "phone": "+40 …",
  "isAdmin": true, "addressLine": "…", "city": "Craiova", "county": "Dolj", "postalCode": "200585", "country": "Romania" }

// AdminUser
{ "id": 2, "email": "ana.popescu@autorent.local", "fullName": "Ana Popescu", "phone": "+40 …",
  "city": "Craiova", "isAdmin": false, "isAccountActive": true }

// PagedResult<T>
{ "items": [T], "page": 1, "pageSize": 20, "totalCount": 3, "totalPages": 1 }

// CarBrandDto
{ "id": 1, "name": "Dacia", "modelCount": 6 }

// FeatureDefinitionDto
{ "id": 1, "name": "1.0 TCe 90 HP", "featureGroup": "Engine", "uniquePerCar": true }

// ExtraOptionDto
{ "id": 1, "name": "Child seat", "price": 15.00, "pricingType": "PerDay" }

// WishlistItemDto
{ "carId": 2, "carModelId": 1, "brandName": "Dacia", "modelName": "Logan", "modelYear": 2024, "seats": 5,
  "licensePlate": "DJ-02-ARC", "status": "Available", "basePricePerDay": 150.00, "dailyRate": 223.00,
  "isAvailable": true, "primaryImageUrl": "https://…", "features": [InstalledFeatureDto] }

// ModelReviewsDto
{ "items": [{ "id": 9, "carModelId": 1, "authorName": "Ana Popescu", "rating": 5, "comment": "…", "rentalEndDate": "2026-12-01T10:00:00+00:00" }],
  "page": 1, "pageSize": 10, "totalCount": 1, "totalPages": 1, "averageRating": 5.0, "reviewCount": 1, "canReview": false, "hasReviewed": true }

// StartPaymentCheckoutResponse
{ "paymentId": 10, "orderId": 4, "orderNumber": "AR-2026-123456",
  "stripeSessionId": "cs_test_…", "checkoutUrl": "https://checkout.stripe.com/…",
  "holdExpiresAt": "2026-11-20T10:45:00+00:00" }
```

Register request: `email` (required, valid, ≤ 256), `password` (8–72 characters), `fullName` (2–150), `phone` (optional).

Update profile request (`PUT /users/me`): `fullName` (required, 2–150), `phone` (optional, ≤ 30), `addressLine` (optional, ≤ 500), `city` (optional, ≤ 100), `county` (optional, ≤ 100), `postalCode` (optional, ≤ 20), `country` (optional, ≤ 100), plus optional `currentPassword` and `newPassword` (8–72 characters, both required if changing password).

## Errors

Every failure is an RFC 9457 `application/problem+json` body with a stable `code` and a `traceId`:

```json
{ "status": 409, "title": "An account with this email already exists.", "code": "auth.email_taken", "traceId": "0HN…" }
```

Validation failures add `errors`, keyed by camelCase field name:

```json
{ "status": 400, "code": "validation.failed", "errors": { "email": ["The Email field is not a valid e-mail address."] } }
```

| Status | Code | When |
|---|---|---|
| 400 | `validation.failed` | Request body fails validation. |
| 400 | `pagination.invalid` / `admin.empty_update` | Invalid paging values, or an empty PATCH body. |
| 400 | `auth.current_password_required` / `auth.new_password_required` | Only one of `currentPassword` or `newPassword` was supplied on `PUT /users/me`. |
| 400 | `dates.invalid_range` / `dates.in_past` / `cart.invalid_extra_option` / `orders.invalid_status` / `review.invalid_rating` | Invalid rental dates, inactive extra option, unknown status filter, or rating outside 1–5. |
| 400 | `price_range.invalid` / `sort.invalid` / `dates.invalid` | Invalid catalog price bounds, sort key, or `[startDate, endDate)` interval. |
| 400 | `filter.invalid_features` / `filter.unknown_feature` / `filter.exclusive_group_conflict` | Malformed/unknown `featureIds`, or >1 feature selected from a `uniquePerCar = true` group (`Engine` / `Transmission`). |
| 400 | `payment.missing_signature` / `payment.invalid_signature` | Missing or invalid `Stripe-Signature` header on `POST /payments/webhook`. |
| 401 | `auth.unauthenticated` | Missing, malformed, expired or wrongly signed token. |
| 401 | `auth.invalid_credentials` | Wrong email or password (the same message for both). |
| 403 | `auth.account_suspended` | Correct credentials, but the account is suspended. |
| 403 | `auth.forbidden` / `cart.forbidden` / `order.forbidden` / `payment.forbidden` / `review.not_eligible` | Authenticated, but not allowed (suspended, not an admin, not the resource owner, or no completed rental for the model). |
| 404 | `user.not_found` / `cart.car_not_found` / `cart.item_not_found` / `checkout.pickup_not_found` / `order.not_found` / `payment.order_not_found` | Target auth, cart, checkout, order, or payment resource does not exist. |
| 404 | `car_model.not_found` / `car.not_found` / `wishlist.car_not_found` / `review.not_found` | Requested car model, car, wishlist target car, or review does not exist (or is inactive). |
| 409 | `auth.email_taken` | The email is already registered (case-insensitive). |
| 409 | `cart.max_items_reached` / `cart.duplicate_car_interval` / `cart.car_unavailable` / `checkout.car_unavailable` / `availability.car_unavailable` / `review.already_exists` | Exceeds 3 cars in cart, overlapping car dates, car unavailable/in maintenance, or user already reviewed this model. |
| 409 | `payment.already_paid` / `availability.already_confirmed` | Order has already been paid or already has confirmed reservations. |
| 422 | `auth.current_password_invalid` | `currentPassword` on `PUT /users/me` did not match the stored password. |
| 422 | `admin.self_lockout` / `admin.payment_webhook_only` / `admin.invalid_order_transition` / `checkout.empty_cart` / `order.cannot_cancel` | Violates a business rule (self-lockout, manual `Paid` transition, illegal order status transition, empty cart at checkout, or non-cancellable order status). |
| 422 | `payment.order_not_payable` / `payment.amount_mismatch` / `payment.currency_mismatch` / `payment.stripe_not_configured` / `payment.live_key_forbidden` | Order is not payable, webhook amount/currency mismatch, or invalid Stripe Test Mode configuration. |
| 429 | `auth.rate_limited` | Too many login/register attempts from one IP (default 10 per minute). |
| 500 | `server.error` | Unexpected error. No internal details are returned. |
