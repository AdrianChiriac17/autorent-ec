import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { TextField } from '../../../components/TextField'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { useCart } from '../../cart/hooks/useCart'
import { formatDays, formatLei, formatShortDateTime } from '../../cart/utils/format'
import { checkoutApi } from '../api/checkoutApi'
import type { CheckoutPreview, PickupLocation } from '../types'

type BillingOverrides = Partial<{
  fullName: string
  phone: string
  addressLine: string
  city: string
  county: string
  postalCode: string
  country: string
}>

export function CheckoutPage() {
  const { state: auth } = useAuth()
  const { state: cartState, clearLocal } = useCart()
  const navigate = useNavigate()
  const user = auth.status === 'authenticated' ? auth.user : null

  const [locations, setLocations] = useState<PickupLocation[] | null>(null)
  const [pickupLocationId, setPickupLocationId] = useState<number | null>(null)
  const [preview, setPreview] = useState<CheckoutPreview | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)

  const [overrides, setOverrides] = useState<BillingOverrides>({})
  const [saveAddress, setSaveAddress] = useState(true)
  const [deliveryAddress, setDeliveryAddress] = useState('')

  const [submitting, setSubmitting] = useState(false)
  const [submitError, setSubmitError] = useState<ApiError | null>(null)

  const fullName = overrides.fullName ?? user?.fullName ?? ''
  const phone = overrides.phone ?? user?.phone ?? ''
  const addressLine = overrides.addressLine ?? user?.addressLine ?? ''
  const city = overrides.city ?? user?.city ?? ''
  const county = overrides.county ?? user?.county ?? ''
  const postalCode = overrides.postalCode ?? user?.postalCode ?? ''
  const country = overrides.country ?? user?.country ?? 'Romania'

  const setField = (key: keyof BillingOverrides) => (value: string) =>
    setOverrides((current) => ({ ...current, [key]: value }))

  useEffect(() => {
    const controller = new AbortController()
    checkoutApi
      .listPickupLocations(controller.signal)
      .then((list) => {
        setLocations(list)
        setPickupLocationId((current) => current ?? list[0]?.id ?? null)
        setLoadError(null)
      })
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') return
        setLocations([])
        setLoadError(error instanceof ApiError ? error.message : 'Could not load pick-up locations.')
      })

    return () => controller.abort()
  }, [])

  const cartItemsCount = cartState.cart?.items.length ?? 0
  const effectivePickupId = pickupLocationId ?? locations?.[0]?.id ?? null

  useEffect(() => {
    if (auth.status !== 'authenticated' || effectivePickupId === null || cartItemsCount === 0) {
      return
    }
    const controller = new AbortController()
    checkoutApi
      .preview({ pickupLocationId: effectivePickupId }, controller.signal)
      .then((data) => {
        setPreview(data)
        setLoadError(null)
      })
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') return
        setLoadError(error instanceof ApiError ? error.message : 'Could not calculate order preview.')
      })

    return () => controller.abort()
  }, [auth.status, effectivePickupId, cartItemsCount])

  if (auth.status === 'loading' || (cartState.status === 'loading' && !cartState.cart) || locations === null) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Preparing checkout…" />
        </div>
      </div>
    )
  }

  if (auth.status === 'anonymous') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>Log in to check out</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Sign in with your account to place your order and track your rentals.
            </p>
            <Link className="btn btn--primary" to="/login" state={{ from: '/checkout' }} style={{ marginTop: 12 }}>
              Log in
            </Link>
          </div>
        </div>
      </div>
    )
  }

  const activePreview =
    preview && preview.pickupLocation.id === effectivePickupId && cartItemsCount > 0 ? preview : null
  const cartItems = activePreview?.items ?? cartState.cart?.items ?? []
  if (cartItems.length === 0) {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>Your cart is empty</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Pick a car before checking out.
            </p>
            <Link className="btn btn--primary" to="/catalog" style={{ marginTop: 12 }}>
              Browse cars
            </Link>
          </div>
        </div>
      </div>
    )
  }

  const selectedPickup = locations.find((l) => l.id === effectivePickupId) ?? locations[0] ?? null
  const isDelivery = selectedPickup?.name.toLowerCase().includes('delivery') ?? false
  const subtotal = activePreview?.subtotal ?? cartState.cart?.subtotal ?? 0
  const pickupFee = activePreview?.pickupFee ?? selectedPickup?.fee ?? 0
  const totalAmount = activePreview?.totalAmount ?? subtotal + pickupFee
  const allAvailable = activePreview?.allAvailable ?? cartState.cart?.allAvailable ?? true

  const fieldError = (name: string) =>
    submitError?.fieldErrors[name]?.[0] ?? submitError?.fieldErrors[`billingAddress.${name}`]?.[0]

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!selectedPickup) return
    setSubmitting(true)
    setSubmitError(null)
    try {
      const created = await checkoutApi.placeOrder({
        pickupLocationId: selectedPickup.id,
        billingAddress: {
          fullName,
          addressLine,
          city,
          county,
          postalCode,
          country,
          phone: phone.trim() || undefined,
        },
        saveAddressToProfile: saveAddress,
        deliveryAddress: isDelivery && deliveryAddress.trim() ? deliveryAddress.trim() : undefined,
      })
      clearLocal()
      navigate(`/orders/${created.orderNumber}/placed`, { state: { order: created } })
    } catch (error: unknown) {
      setSubmitError(error instanceof ApiError ? error : new ApiError(0, 'unknown', 'Could not place order.'))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="page">
      <div className="wrap">
        <p className="crumbs">
          <Link to="/cart">Cart</Link> / Checkout
        </p>
        <h1>Checkout</h1>

        {loadError && (
          <div style={{ marginTop: 12 }}>
            <Alert>{loadError}</Alert>
          </div>
        )}
        {submitError && Object.keys(submitError.fieldErrors).length === 0 && (
          <div style={{ marginTop: 12 }}>
            <Alert>{submitError.message}</Alert>
          </div>
        )}
        {!allAvailable && (
          <div style={{ marginTop: 12 }}>
            <Alert>
              One or more cars in your cart are unavailable. Update dates in your cart before placing the order.
            </Alert>
          </div>
        )}

        <form className="split" onSubmit={handleSubmit}>
          <div className="stack">
            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 14 }}>Who is renting</h2>
              <div className="cols2">
                <TextField
                  label="Full name"
                  value={fullName}
                  onChange={(e) => setField('fullName')(e.target.value)}
                  error={fieldError('fullName')}
                  required
                />
                <TextField
                  label="Phone"
                  type="tel"
                  value={phone}
                  onChange={(e) => setField('phone')(e.target.value)}
                  error={fieldError('phone')}
                  hint="We call this number if the hand-over time changes."
                />
              </div>
              <TextField
                label="Email"
                type="email"
                value={user?.email ?? ''}
                disabled
                hint="Order confirmations are tied to your account email."
                className="mb-0"
              />
            </section>

            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 14 }}>Billing address</h2>
              <TextField
                label="Street and number"
                value={addressLine}
                onChange={(e) => setField('addressLine')(e.target.value)}
                error={fieldError('addressLine')}
                required
              />
              <div className="cols3">
                <TextField
                  label="City"
                  value={city}
                  onChange={(e) => setField('city')(e.target.value)}
                  error={fieldError('city')}
                  required
                />
                <TextField
                  label="County"
                  value={county}
                  onChange={(e) => setField('county')(e.target.value)}
                  error={fieldError('county')}
                  required
                />
                <TextField
                  label="Postal code"
                  value={postalCode}
                  onChange={(e) => setField('postalCode')(e.target.value)}
                  error={fieldError('postalCode')}
                  required
                />
              </div>
              <label className="check">
                <input type="checkbox" checked={saveAddress} onChange={(e) => setSaveAddress(e.target.checked)} /> Save
                this address to my account
              </label>
            </section>

            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 6 }}>Where do you collect the cars?</h2>
              <p className="muted">One place for the whole order.</p>
              {locations.map((loc) => (
                <label key={loc.id} className="pick">
                  <input
                    type="radio"
                    name="pickup"
                    value={loc.id}
                    checked={selectedPickup?.id === loc.id}
                    onChange={() => setPickupLocationId(loc.id)}
                  />
                  <span>
                    <b>{loc.name}</b>
                    <span className="muted">{loc.address}</span>
                  </span>
                  <span className="fee">{loc.fee > 0 ? formatLei(loc.fee) : 'free'}</span>
                </label>
              ))}
              {isDelivery && (
                <TextField
                  label="Delivery address"
                  placeholder="Street, number, building"
                  value={deliveryAddress}
                  onChange={(e) => setDeliveryAddress(e.target.value)}
                  required
                  className="mb-0"
                />
              )}
            </section>
          </div>

          <aside className="sum slip" aria-label="Order summary">
            <div className="perf" aria-hidden="true" />
            <div className="sum__in">
              <h2>Your order</h2>
              {cartItems.map((item) => (
                <div key={item.id} style={{ marginBottom: 12 }}>
                  <p style={{ marginBottom: 4 }}>
                    <KeyTag label={item.licensePlate} size="sm" />{' '}
                    <b>
                      {item.brandName} {item.modelName}
                    </b>
                  </p>
                  <p className="fine" style={{ margin: 0 }}>
                    {formatShortDateTime(item.startDate)} to {formatShortDateTime(item.endDate)}.{' '}
                    {item.extraOptions.length > 0
                      ? `${item.extraOptions.map((e) => e.name).join(', ')}.`
                      : 'No extras.'}
                  </p>
                </div>
              ))}
              <hr />
              <dl className="lines">
                {cartItems.map((item) => (
                  <div key={item.id}>
                    <dt>
                      {item.brandName} {item.modelName}, {formatDays(item.rentalDays)}
                    </dt>
                    <dd>{formatLei(item.lineTotal)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up</dt>
                  <dd>{pickupFee > 0 ? formatLei(pickupFee) : 'free'}</dd>
                </div>
                <div className="total">
                  <dt>Total</dt>
                  <dd>{formatLei(totalAmount)}</dd>
                </div>
              </dl>

              <p style={{ margin: '18px 0 0' }}>
                <Button
                  type="submit"
                  busy={submitting}
                  disabled={!allAvailable || !selectedPickup}
                  className="btn--block"
                >
                  Place order
                </Button>
              </p>
              <p className="fine">
                Creates an unpaid order with locked price snapshots. Card payment via Stripe confirms the reservation on
                the next step.
              </p>
              <p className="fine">
                <Link to="/cart">Back to the cart</Link>
              </p>
            </div>
          </aside>
        </form>
      </div>
    </div>
  )
}
