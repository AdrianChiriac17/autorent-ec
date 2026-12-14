import { useEffect, useState } from 'react'
import { Link, useLocation, useParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatLei, formatShortDate, formatShortDateTime } from '../../cart/utils/format'
import { ordersApi } from '../../orders/api/ordersApi'
import type { OrderDetail } from '../../orders/types'

export function OrderPlacedPage() {
  const { orderNumber } = useParams()
  const location = useLocation()
  const { state: auth } = useAuth()
  const initialOrder = (location.state as { order?: OrderDetail } | null)?.order ?? null

  const [fetchedOrder, setFetchedOrder] = useState<OrderDetail | null>(null)
  const [loadedForNumber, setLoadedForNumber] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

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
        setError(err instanceof ApiError ? err.message : 'Could not load order confirmation.')
        setLoadedForNumber(orderNumber)
      })

    return () => controller.abort()
  }, [auth.status, orderNumber])

  const order =
    fetchedOrder?.orderNumber === orderNumber
      ? fetchedOrder
      : initialOrder?.orderNumber === orderNumber
        ? initialOrder
        : null
  const isLoading = auth.status === 'authenticated' && Boolean(orderNumber) && !order && loadedForNumber !== orderNumber

  if (auth.status === 'loading' || isLoading) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading order confirmation…" />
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
              Go to my rentals
            </Link>
          </p>
        </div>
      </div>
    )
  }

  const isPaid = order.paymentStatus === 'Paid'

  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 820 }}>
        <p>
          <span className={`stamp ${isPaid ? 'stamp--ok' : 'stamp--no'}`}>
            {isPaid ? 'Paid' : 'Awaiting payment'}
          </span>
        </p>
        <h1 style={{ marginTop: 12 }}>
          {isPaid ? 'Paid. Your keys are waiting.' : 'Order placed. Awaiting card payment.'}
        </h1>
        <p className="lede" style={{ marginTop: 12 }}>
          {isPaid
            ? 'Your cars are reserved for you. Bring your driving licence and this order number to the pick-up.'
            : 'Your order number and price snapshots are saved below. Orders are marked Paid only after verified Stripe confirmation.'}
        </p>

        <div className="slip" style={{ marginTop: 24 }}>
          <div className="perf" aria-hidden="true" />
          <div className="sum__in">
            <div className="row row--between">
              <div className="field-read">
                <small>Order number</small>
                <b>{order.orderNumber}</b>
              </div>
              <div className="field-read">
                <small>Placed</small>
                <b>{formatShortDate(order.createdAt)}</b>
              </div>
              <div className="field-read">
                <small>Pick-up</small>
                <b>{order.pickupLocationName}</b>
              </div>
            </div>
            <hr />
            {order.items.map((item) => (
              <div key={item.id} style={{ marginBottom: 12 }}>
                <p style={{ marginBottom: 4 }}>
                  <KeyTag label={item.licensePlate} size="sm" /> <b>{item.description}</b>{' '}
                  {isPaid && item.bookingReference && <span className="muted">Booking {item.bookingReference}</span>}
                </p>
                <p className="fine" style={{ margin: 0 }}>
                  {formatShortDateTime(item.startDate)} to {formatShortDateTime(item.endDate)}.{' '}
                  {item.extraOptions.length > 0
                    ? item.extraOptions.map((e) => e.name).join(', ')
                    : 'No extras.'}
                </p>
              </div>
            ))}
            <hr />
            <dl className="lines">
              <div>
                <dt>Cars and extras</dt>
                <dd>{formatLei(order.subtotal)}</dd>
              </div>
              <div>
                <dt>Pick-up at {order.pickupLocationName}</dt>
                <dd>{order.pickupFee > 0 ? formatLei(order.pickupFee) : 'free'}</dd>
              </div>
              <div className="total">
                <dt>Total</dt>
                <dd>{formatLei(order.totalAmount)}</dd>
              </div>
            </dl>
            {!isPaid && (
              <p style={{ margin: '18px 0 0' }}>
                <button className="btn btn--primary btn--block" type="button" disabled>
                  Pay {formatLei(order.totalAmount)} with Stripe (coming in payment phase)
                </button>
              </p>
            )}
            <p className="fine">
              Payment is handled server-side through Stripe Test Mode webhooks. Card details never reach AutoRent.
            </p>
          </div>
        </div>

        <p style={{ marginTop: 20 }} className="row">
          <Link className="btn" to={`/rentals/${order.orderNumber}`}>
            See this order
          </Link>
          <Link className="btn btn--quiet" to="/catalog">
            Back to the cars
          </Link>
        </p>
      </div>
    </div>
  )
}
