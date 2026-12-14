import { Link, useParams } from 'react-router'
import { KeyTag } from '../../../components/KeyTag'
import { formatLei } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

export function OrderPlacedPage() {
  const { orderNumber } = useParams()
  const { customerOrders, payCustomerOrder } = useMockStore()

  const order = customerOrders.find((o) => o.orderNumber === orderNumber) ?? customerOrders[0]!

  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 820 }}>
        <p>
          <span className={`stamp ${order.isPaid ? 'stamp--ok' : 'stamp--no'}`}>
            {order.isPaid ? 'Paid' : 'Awaiting payment'}
          </span>
        </p>
        <h1 style={{ marginTop: 12 }}>
          {order.isPaid ? 'Paid. Your keys are waiting.' : 'Order placed. Pay to reserve your cars.'}
        </h1>
        <p className="lede" style={{ marginTop: 12 }}>
          {order.isPaid
            ? 'Your cars are reserved for you. Bring your driving licence and this order number to the pick-up.'
            : 'Your order number is below. The cars are reserved for you once the card payment goes through.'}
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
                <b>{order.placedAtLabel}</b>
              </div>
              <div className="field-read">
                <small>Pick-up</small>
                <b>{order.pickupName}</b>
              </div>
            </div>
            <hr />
            {order.items.map((item) => (
              <div key={item.plate} style={{ marginBottom: 12 }}>
                <p style={{ marginBottom: 4 }}>
                  <KeyTag label={item.plate} size="sm" /> <b>{item.modelName}</b>{' '}
                  {order.isPaid && item.bookingRef && <span className="muted">Booking {item.bookingRef}</span>}
                </p>
                <p className="fine" style={{ margin: 0 }}>
                  {item.fromLabel} to {item.toLabel}. {item.extrasSummary}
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
                <dt>Pick-up at {order.pickupName}</dt>
                <dd>{order.pickupFee > 0 ? formatLei(order.pickupFee) : 'free'}</dd>
              </div>
              <div className="total">
                <dt>Total</dt>
                <dd>{formatLei(order.total)}</dd>
              </div>
            </dl>
            {!order.isPaid && (
              <p style={{ margin: '18px 0 0' }}>
                <button
                  className="btn btn--primary btn--block"
                  type="button"
                  onClick={() => payCustomerOrder(order.orderNumber)}
                >
                  Pay {formatLei(order.total)} by card
                </button>
              </p>
            )}
            <p className="fine">Payment is handled by Stripe. Card details never reach AutoRent.</p>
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
