import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { KeyTag } from '../../../components/KeyTag'
import { TextField } from '../../../components/TextField'
import {
  computeRentalDays,
  extraCost,
  formatDays,
  formatLei,
  formatShortDateTime,
  PICKUP_LOCATIONS,
  type PickupLocationId,
} from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'
import { useAuth } from '../../auth/hooks/useAuth'

export function CheckoutPage() {
  const { state } = useAuth()
  const { cartItems, placeOrder } = useMockStore()
  const navigate = useNavigate()
  const user = state.status === 'authenticated' ? state.user : null

  const [fullName, setFullName] = useState(user?.fullName ?? 'Ana Popescu')
  const [phone, setPhone] = useState(user?.phone ?? '0744 123 456')
  const [email, setEmail] = useState(user?.email ?? 'ana.popescu@autorent.local')

  const [addressLine, setAddressLine] = useState(user?.addressLine ?? 'Str. Alexandru Ioan Cuza 14, ap. 6')
  const [city, setCity] = useState(user?.city ?? 'Craiova')
  const [county, setCounty] = useState(user?.county ?? 'Dolj')
  const [postalCode, setPostalCode] = useState(user?.postalCode ?? '200585')
  const [saveAddress, setSaveAddress] = useState(true)

  const [pickupId, setPickupId] = useState<PickupLocationId>('office')
  const [deliveryAddress, setDeliveryAddress] = useState('')

  const selectedPickup = PICKUP_LOCATIONS.find((p) => p.id === pickupId) ?? PICKUP_LOCATIONS[0]!
  const lineSummaries = cartItems.map((item) => {
    const days = Math.max(1, computeRentalDays(item.from, item.to))
    const extrasSum = item.extras.reduce((sum, name) => sum + extraCost(name, days), 0)
    const lineTotal = days * item.dailyRate + extrasSum
    return { item, days, lineTotal }
  })
  const subtotal = lineSummaries.reduce((sum, entry) => sum + entry.lineTotal, 0)
  const grandTotal = subtotal + selectedPickup.fee

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const created = placeOrder({
      billingName: fullName,
      billingAddress: `${addressLine}\n${postalCode} ${city}, ${county}, Romania`,
      pickupId,
    })
    if (created) {
      navigate(`/orders/${created.orderNumber}/placed`)
    }
  }

  if (cartItems.length === 0) {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>Your cart is empty</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Pick a car before checking out.
            </p>
            <Link className="btn btn--primary" to="/catalog">
              Browse cars
            </Link>
          </div>
        </div>
      </div>
    )
  }

  return (
    <div className="page">
      <div className="wrap">
        <p className="crumbs">
          <Link to="/cart">Cart</Link> / Checkout
        </p>
        <h1>Checkout</h1>

        <form className="split" onSubmit={handleSubmit}>
          <div className="stack">
            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 14 }}>Who is renting</h2>
              <div className="cols2">
                <TextField label="Full name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
                <TextField
                  label="Phone"
                  type="tel"
                  value={phone}
                  onChange={(e) => setPhone(e.target.value)}
                  hint="We call this number if the hand-over time changes."
                  required
                />
              </div>
              <TextField
                label="Email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                hint="The order confirmation goes here."
                className="mb-0"
                required
              />
            </section>

            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 14 }}>Billing address</h2>
              <TextField
                label="Street and number"
                value={addressLine}
                onChange={(e) => setAddressLine(e.target.value)}
                required
              />
              <div className="cols3">
                <TextField label="City" value={city} onChange={(e) => setCity(e.target.value)} required />
                <TextField label="County" value={county} onChange={(e) => setCounty(e.target.value)} required />
                <TextField label="Postal code" value={postalCode} onChange={(e) => setPostalCode(e.target.value)} required />
              </div>
              <label className="check">
                <input type="checkbox" checked={saveAddress} onChange={(e) => setSaveAddress(e.target.checked)} /> Save
                this address to my account
              </label>
            </section>

            <section className="slip slip--pad">
              <h2 style={{ marginBottom: 6 }}>Where do you collect the cars?</h2>
              <p className="muted">One place for the whole order.</p>
              {PICKUP_LOCATIONS.map((loc) => (
                <label key={loc.id} className="pick">
                  <input
                    type="radio"
                    name="pickup"
                    value={loc.id}
                    checked={pickupId === loc.id}
                    onChange={() => setPickupId(loc.id)}
                  />
                  <span>
                    <b>{loc.name}</b>
                    <span className="muted">{loc.description}</span>
                  </span>
                  <span className="fee">{loc.fee > 0 ? formatLei(loc.fee) : 'free'}</span>
                </label>
              ))}
              {pickupId === 'delivery' && (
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
              {lineSummaries.map(({ item }) => (
                <div key={item.id} style={{ marginBottom: 12 }}>
                  <p style={{ marginBottom: 4 }}>
                    <KeyTag label={item.plate} size="sm" /> <b>{item.modelName}</b>
                  </p>
                  <p className="fine" style={{ margin: 0 }}>
                    {formatShortDateTime(item.from)} to {formatShortDateTime(item.to)}.{' '}
                    {item.extras.length > 0 ? `${item.extras.join(', ')}.` : 'No extras.'}
                  </p>
                </div>
              ))}
              <hr />
              <dl className="lines">
                {lineSummaries.map(({ item, days, lineTotal }) => (
                  <div key={item.id}>
                    <dt>
                      {item.modelName}, {formatDays(days)}
                    </dt>
                    <dd>{formatLei(lineTotal)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up</dt>
                  <dd>{selectedPickup.fee > 0 ? formatLei(selectedPickup.fee) : 'free'}</dd>
                </div>
                <div className="total">
                  <dt>Total</dt>
                  <dd>{formatLei(grandTotal)}</dd>
                </div>
              </dl>

              <p style={{ margin: '18px 0 0' }}>
                <button className="btn btn--primary btn--block" type="submit">
                  Place order
                </button>
              </p>
              <p className="fine">
                You pay by card on the next step. Prices and availability were checked again when this page opened.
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
