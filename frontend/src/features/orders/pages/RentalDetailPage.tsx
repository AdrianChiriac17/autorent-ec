import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import { StatusChip } from '../../../components/StatusChip'
import { formatDays, formatLei, plateToParam } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

export function RentalDetailPage() {
  const { orderNumber } = useParams()
  const { customerOrders } = useMockStore()
  const order =
    customerOrders.find((o) => o.orderNumber === orderNumber) ??
    customerOrders.find((o) => o.orderNumber === 'AR-2026-000052') ??
    customerOrders[0]!

  const [rating, setRating] = useState<string>('')
  const [comment, setComment] = useState('')
  const [reviewSaved, setReviewSaved] = useState(false)

  const primaryItem = order.items[0]!
  const isReturned = order.statusLabel === 'Returned'
  const isHandedOver = isReturned || order.statusLabel === 'On the road'
  const isPaid = order.isPaid || isHandedOver

  function handleReviewSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!rating) return
    setReviewSaved(true)
  }

  return (
    <div className="page">
      <div className="wrap">
        <p className="crumbs">
          <Link to="/rentals">My rentals</Link> / {order.orderNumber}
        </p>
        <div className="row">
          <h1>Order {order.orderNumber}</h1>
          <StatusChip tone={order.chipTone}>{order.statusLabel}</StatusChip>
        </div>

        <div className="slip slip--pad" style={{ marginTop: 24 }}>
          <ol className="steps">
            <li className="done">
              <b>Order placed</b>
              {order.placedAtLabel}
            </li>
            <li className={isPaid ? 'done' : undefined}>
              <b>Paid</b>
              {isPaid ? order.paidAtLabel ?? 'Confirmed' : 'Pending'}
            </li>
            <li className={isHandedOver ? 'done' : undefined}>
              <b>Car handed over</b>
              {isHandedOver ? primaryItem.fromLabel : 'At pick-up'}
            </li>
            <li className={isReturned ? 'done' : undefined}>
              <b>Car returned</b>
              {isReturned ? primaryItem.toLabel : 'At return'}
            </li>
          </ol>
        </div>

        <div className="split">
          <div className="stack">
            {order.items.map((item) => (
              <article key={item.plate} className="item slip" style={{ margin: 0 }}>
                <div className="item__img" style={item.image ? undefined : { color: item.silhouetteColor }}>
                  {item.image ? (
                    <img src={item.image} alt={item.modelName} />
                  ) : (
                    <CarSilhouette shape={item.silhouette} />
                  )}
                </div>
                <div>
                  <div className="item__head">
                    <h2>
                      <Link to={`/cars/${plateToParam(item.plate)}`} style={{ color: 'inherit' }}>
                        {item.modelName} {item.year}
                      </Link>
                    </h2>
                    <KeyTag label={item.plate} />
                  </div>
                  {item.bookingRef && (
                    <p className="muted" style={{ margin: 0 }}>
                      Booking {item.bookingRef}
                    </p>
                  )}
                  <div className="item__when">
                    <div className="field-read">
                      <small>Pick-up</small>
                      <b>{item.fromLabel}</b>
                    </div>
                    <div className="field-read">
                      <small>Return</small>
                      <b>{item.toLabel}</b>
                    </div>
                    <div className="field-read">
                      <small>Length</small>
                      <b>{formatDays(item.days)}</b>
                    </div>
                  </div>
                  <dl className="lines">
                    <div>
                      <dt>{item.modelName}, daily rate snapshot</dt>
                      <dd>{formatLei(item.dailyRate)} a day</dd>
                    </div>
                    <div>
                      <dt>Extras</dt>
                      <dd>{item.extrasSummary}</dd>
                    </div>
                    <div>
                      <dt>
                        {formatDays(item.days)} × {item.dailyRate} lei
                      </dt>
                      <dd>
                        <b>{formatLei(item.lineTotal)}</b>
                      </dd>
                    </div>
                  </dl>
                  <p className="fine">Prices as they were on the day you ordered.</p>
                </div>
              </article>
            ))}

            {isReturned && (
              <form className="slip slip--pad" onSubmit={handleReviewSubmit}>
                {reviewSaved && (
                  <Alert tone="success">
                    Thanks. Your review of the {primaryItem.modelName} is saved.
                  </Alert>
                )}
                <h2 style={{ marginBottom: 6 }}>How was the {primaryItem.modelName.split(' ').at(-1)}?</h2>
                <p className="muted">Your review appears on the {primaryItem.modelName} page with your first name.</p>
                <fieldset className="field" style={{ border: 0, padding: 0, marginInline: 0 }}>
                  <legend>Rating</legend>
                  <span className="starpick">
                    {(['5', '4', '3', '2', '1'] as const).map((star) => (
                      <span key={star}>
                        <input
                          type="radio"
                          name="stars"
                          id={`s${star}`}
                          value={star}
                          checked={rating === star}
                          onChange={(e) => setRating(e.target.value)}
                          required
                        />
                        <label htmlFor={`s${star}`} title={`${star} out of 5`}>
                          ★
                        </label>
                      </span>
                    ))}
                  </span>
                </fieldset>
                <div className="field">
                  <label htmlFor="r-text">Your review</label>
                  <textarea
                    className="input"
                    id="r-text"
                    placeholder="What should the next renter know?"
                    value={comment}
                    onChange={(e) => setComment(e.target.value)}
                  />
                </div>
                <button className="btn btn--primary" type="submit">
                  Save review
                </button>
              </form>
            )}
          </div>

          <aside className="sum slip">
            <div className="perf" aria-hidden="true" />
            <div className="sum__in">
              <h2>Receipt</h2>
              <dl className="lines">
                {order.items.map((item) => (
                  <div key={item.plate}>
                    <dt>
                      {item.modelName}, {item.plate}
                    </dt>
                    <dd>{formatLei(item.lineTotal)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up at {order.pickupName}</dt>
                  <dd>{order.pickupFee > 0 ? formatLei(order.pickupFee) : 'free'}</dd>
                </div>
                <div className="total">
                  <dt>{order.isPaid ? 'Total paid' : 'Total due'}</dt>
                  <dd>{formatLei(order.total)}</dd>
                </div>
              </dl>
              <hr />
              <p style={{ marginBottom: 4 }}>
                <b>{order.isPaid ? 'Paid by card' : 'Payment pending'}</b>
              </p>
              <p className="fine" style={{ margin: 0 }}>
                {order.isPaid ? order.paidAtLabel ?? 'Confirmed through Stripe.' : 'Not paid yet.'}
              </p>
              <hr />
              <p style={{ marginBottom: 4 }}>
                <b>Billing address</b>
              </p>
              <p className="fine" style={{ margin: 0, whiteSpace: 'pre-line' }}>
                {order.billingName}
                {'\n'}
                {order.billingAddress}
              </p>
            </div>
          </aside>
        </div>
      </div>
    </div>
  )
}
