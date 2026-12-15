import { useEffect, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { StatusChip } from '../../../components/StatusChip'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatDays, formatLei, formatShortDate, formatShortDateTime, plateToParam } from '../../cart/utils/format'
import { paymentsApi } from '../../checkout/api/paymentsApi'
import { ordersApi } from '../api/ordersApi'
import type { OrderDetail } from '../types'
import { getOrderStatusDisplay } from '../utils/orderDisplay'

export function RentalDetailPage() {
  const { orderNumber } = useParams()
  const location = useLocation()
  const { state: auth } = useAuth()

  const [fetchedOrder, setFetchedOrder] = useState<OrderDetail | null>(null)
  const [loadedForNumber, setLoadedForNumber] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cancelling, setCancelling] = useState(false)
  const [startingPayment, setStartingPayment] = useState(false)
  const [paymentError, setPaymentError] = useState<string | null>(null)

  useEffect(() => {
    if (auth.status !== 'authenticated' || !orderNumber) {
      return
    }
    const controller = new AbortController()
    ordersApi
      .getByNumber(orderNumber, controller.signal)
      .then((data) => {
        setFetchedOrder(data)
        setError(null)
        setLoadedForNumber(orderNumber)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load order details.')
        setLoadedForNumber(orderNumber)
      })

    return () => controller.abort()
  }, [auth.status, orderNumber])

  const order = fetchedOrder?.orderNumber === orderNumber ? fetchedOrder : null
  const isLoading = auth.status === 'authenticated' && Boolean(orderNumber) && loadedForNumber !== orderNumber

  async function handleCancel() {
    if (!order) return
    setCancelling(true)
    setError(null)
    try {
      const updated = await ordersApi.cancel(order.id)
      setFetchedOrder(updated)
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Could not cancel this order.')
    } finally {
      setCancelling(false)
    }
  }

  async function handlePayNow() {
    if (!order) return
    setStartingPayment(true)
    setPaymentError(null)
    try {
      const session = await paymentsApi.startCheckout(order.id)
      paymentsApi.redirectToCheckout(session.checkoutUrl)
    } catch (err: unknown) {
      setPaymentError(err instanceof ApiError ? err.message : 'Could not start Stripe Checkout.')
      setStartingPayment(false)
    }
  }

  if (auth.status === 'loading' || isLoading) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading order details…" />
        </div>
      </div>
    )
  }

  if (auth.status === 'anonymous') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>Log in to view this order</h1>
            <Link className="btn btn--primary" to="/login" state={{ from: location.pathname }} style={{ marginTop: 12 }}>
              Log in
            </Link>
          </div>
        </div>
      </div>
    )
  }

  if (error || !order) {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <Alert>{error ?? 'Order not found.'}</Alert>
          <p style={{ marginTop: 16 }}>
            <Link className="btn" to="/rentals">
              Back to my rentals
            </Link>
          </p>
        </div>
      </div>
    )
  }

  const display = getOrderStatusDisplay(order.status)
  const isReturned = order.status === 'Delivered'
  const isHandedOver = isReturned || order.status === 'Shipped'
  const isPaid = order.paymentStatus === 'Paid' || isHandedOver
  const primaryItem = order.items[0]

  return (
    <div className="page">
      <div className="wrap">
        <p className="crumbs">
          <Link to="/rentals">My rentals</Link> / {order.orderNumber}
        </p>
        <div className="row row--between">
          <div className="row">
            <h1>Order {order.orderNumber}</h1>
            <StatusChip tone={display.tone}>{display.label}</StatusChip>
          </div>
          {order.canCancel && (
            <button type="button" className="btn btn--quiet" disabled={cancelling} onClick={() => void handleCancel()}>
              {cancelling ? 'Cancelling…' : 'Cancel order'}
            </button>
          )}
        </div>

        <div className="slip slip--pad" style={{ marginTop: 24 }}>
          <ol className="steps">
            <li className="done">
              <b>Order placed</b>
              {formatShortDate(order.createdAt)}
            </li>
            <li className={isPaid ? 'done' : undefined}>
              <b>Paid</b>
              {isPaid ? 'Confirmed' : 'Pending'}
            </li>
            <li className={isHandedOver ? 'done' : undefined}>
              <b>Car handed over</b>
              {isHandedOver && primaryItem ? formatShortDateTime(primaryItem.startDate) : 'At pick-up'}
            </li>
            <li className={isReturned ? 'done' : undefined}>
              <b>Car returned</b>
              {isReturned && primaryItem ? formatShortDateTime(primaryItem.endDate) : 'At return'}
            </li>
          </ol>
        </div>

        <div className="split">
          <div className="stack">
            {order.items.map((item) => (
              <article key={item.id} className="item slip" style={{ margin: 0 }}>
                <div className="item__img">
                  {item.imageUrl ? <img src={item.imageUrl} alt={item.description} /> : <CarSilhouette shape="hatch" />}
                </div>
                <div>
                  <div className="item__head">
                    <h2>
                      <Link to={`/cars/${plateToParam(item.licensePlate)}`} style={{ color: 'inherit' }}>
                        {item.description}
                      </Link>
                    </h2>
                    <KeyTag label={item.licensePlate} />
                  </div>
                  {item.bookingReference && (
                    <p className="muted" style={{ margin: 0 }}>
                      Booking {item.bookingReference}
                      {item.reservationStatus ? ` · ${item.reservationStatus}` : ''}
                    </p>
                  )}
                  <div className="item__when">
                    <div className="field-read">
                      <small>Pick-up</small>
                      <b>{formatShortDateTime(item.startDate)}</b>
                    </div>
                    <div className="field-read">
                      <small>Return</small>
                      <b>{formatShortDateTime(item.endDate)}</b>
                    </div>
                    <div className="field-read">
                      <small>Length</small>
                      <b>{formatDays(item.rentalDays)}</b>
                    </div>
                  </div>
                  <dl className="lines">
                    <div>
                      <dt>Daily rate snapshot</dt>
                      <dd>{formatLei(item.dailyRate)} a day</dd>
                    </div>
                    {item.features.length > 0 && (
                      <div>
                        <dt>Installed features</dt>
                        <dd className="lines__wrap">{item.features.map((f) => f.name).join(', ')}</dd>
                      </div>
                    )}
                    <div>
                      <dt>Extras</dt>
                      <dd className="lines__wrap">
                        {item.extraOptions.length > 0
                          ? item.extraOptions.map((e) => `${e.name} (${formatLei(e.totalPrice)})`).join(', ')
                          : 'None'}
                      </dd>
                    </div>
                    <div>
                      <dt>
                        {formatDays(item.rentalDays)} × {item.dailyRate} lei
                        {item.extrasTotal > 0 ? ` + ${formatLei(item.extrasTotal)}` : ''}
                      </dt>
                      <dd>
                        <b>{formatLei(item.lineTotal)}</b>
                      </dd>
                    </div>
                  </dl>
                  <p className="fine">Prices locked as immutable snapshots on the day you ordered.</p>
                </div>
              </article>
            ))}
          </div>

          <aside className="sum slip">
            <div className="perf" aria-hidden="true" />
            <div className="sum__in">
              <h2>Receipt</h2>
              <dl className="lines">
                {order.items.map((item) => (
                  <div key={item.id}>
                    <dt>{item.description}</dt>
                    <dd>{formatLei(item.lineTotal)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up at {order.pickupLocationName}</dt>
                  <dd>{order.pickupFee > 0 ? formatLei(order.pickupFee) : 'free'}</dd>
                </div>
                <div className="total">
                  <dt>{isPaid ? 'Total paid' : 'Total due'}</dt>
                  <dd>{formatLei(order.totalAmount)}</dd>
                </div>
              </dl>
              <hr />
              <p style={{ marginBottom: 4 }}>
                <b>{isPaid ? 'Paid by card' : 'Payment pending'}</b>
              </p>
              <p className="fine" style={{ margin: 0 }}>
                {isPaid ? 'Confirmed through Stripe.' : 'Not paid yet.'}
              </p>
              {!isPaid && order.status === 'New' && (
                <div style={{ marginTop: 12 }}>
                  <button
                    type="button"
                    className="btn btn--primary btn--block"
                    disabled={startingPayment}
                    onClick={() => void handlePayNow()}
                  >
                    {startingPayment ? 'Redirecting to Stripe…' : `Pay ${formatLei(order.totalAmount)} with Stripe`}
                  </button>
                  {paymentError && (
                    <div style={{ marginTop: 10 }}>
                      <Alert tone="error">{paymentError}</Alert>
                    </div>
                  )}
                </div>
              )}
              <hr />
              <p style={{ marginBottom: 4 }}>
                <b>Billing address</b>
              </p>
              <p className="fine" style={{ margin: 0, whiteSpace: 'pre-line' }}>
                {order.billingAddressSnapshot}
              </p>
            </div>
          </aside>
        </div>
      </div>
    </div>
  )
}
