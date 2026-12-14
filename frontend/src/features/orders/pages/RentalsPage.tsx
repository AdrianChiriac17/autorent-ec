import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { StatusChip } from '../../../components/StatusChip'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatDateRangeShort, formatLei, formatShortDate } from '../../cart/utils/format'
import { ordersApi } from '../api/ordersApi'
import type { OrderSummary } from '../types'
import { getOrderStatusDisplay, type OrderTab } from '../utils/orderDisplay'

type TabValue = 'all' | OrderTab

const TABS: readonly { value: TabValue; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'upcoming', label: 'Upcoming' },
  { value: 'road', label: 'On the road' },
  { value: 'past', label: 'Past' },
]

export function RentalsPage() {
  const { state: auth } = useAuth()
  const authUserId = auth.status === 'authenticated' ? auth.user.id : null
  const [loadedForUserId, setLoadedForUserId] = useState<number | null>(null)
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busyOrderId, setBusyOrderId] = useState<number | null>(null)
  const [activeTab, setActiveTab] = useState<TabValue>('all')

  useEffect(() => {
    if (authUserId === null) {
      return
    }
    const controller = new AbortController()
    ordersApi
      .list({ page: 1, pageSize: 50 }, controller.signal)
      .then((page) => {
        setOrders(page.items)
        setError(null)
        setLoadedForUserId(authUserId)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load your orders.')
        setLoadedForUserId(authUserId)
      })

    return () => controller.abort()
  }, [authUserId])

  async function handleCancel(orderId: number) {
    setBusyOrderId(orderId)
    setError(null)
    try {
      const updated = await ordersApi.cancel(orderId)
      setOrders((current) =>
        current.map((o) =>
          o.id === orderId
            ? { ...o, status: updated.status, canCancel: updated.canCancel, items: updated.items }
            : o,
        ),
      )
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Could not cancel this order.')
    } finally {
      setBusyOrderId(null)
    }
  }

  const isLoading = authUserId !== null && loadedForUserId !== authUserId

  if (auth.status === 'loading' || isLoading) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading your rentals…" />
        </div>
      </div>
    )
  }

  if (auth.status === 'anonymous') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>My rentals</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Log in to see your past and upcoming orders.
            </p>
            <Link className="btn btn--primary" to="/login" state={{ from: '/rentals' }} style={{ marginTop: 12 }}>
              Log in
            </Link>
          </div>
        </div>
      </div>
    )
  }

  const visibleOrders = loadedForUserId === authUserId ? orders : []
  const shown = visibleOrders.filter((order) => {
    if (activeTab === 'all') return true
    return getOrderStatusDisplay(order.status).tab === activeTab
  })

  return (
    <div className="page">
      <div className="wrap" style={{ maxWidth: 900 }}>
        <h1>My rentals</h1>
        <div className="tabs" style={{ margin: '20px 0' }}>
          {TABS.map((tab) => (
            <button
              key={tab.value}
              type="button"
              aria-pressed={activeTab === tab.value}
              onClick={() => setActiveTab(tab.value)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        {error && (
          <div style={{ marginBottom: 16 }}>
            <Alert>{error}</Alert>
          </div>
        )}

        {shown.length === 0 ? (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>Nothing here</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              No rental matches this tab. <Link to="/catalog">Browse cars</Link>
            </p>
          </div>
        ) : (
          <div className="stack">
            {shown.map((order) => {
              const display = getOrderStatusDisplay(order.status)
              const isBusy = busyOrderId === order.id
              return (
                <article key={order.id} className="rental slip">
                  <div className="row row--between">
                    <h2 style={{ fontSize: '1.25rem' }}>
                      <Link to={`/rentals/${order.orderNumber}`} style={{ color: 'inherit' }}>
                        Order {order.orderNumber}
                      </Link>
                    </h2>
                    <StatusChip tone={display.tone}>{display.label}</StatusChip>
                  </div>
                  <p className="muted" style={{ margin: '4px 0 0' }}>
                    Placed {formatShortDate(order.createdAt)} · Pick-up: {order.pickupLocationName}
                  </p>
                  <ul className="rental__cars">
                    {order.items.map((item) => (
                      <li key={item.id}>
                        <KeyTag label={item.licensePlate} size="sm" /> {item.description}{' '}
                        <span className="muted">{formatDateRangeShort(item.startDate, item.endDate)}</span>
                      </li>
                    ))}
                  </ul>
                  <div className="row row--between">
                    <span>
                      {order.status === 'New' ? (
                        <>
                          <Link className="btn btn--primary" to={`/orders/${order.orderNumber}/placed`}>
                            View payment slip
                          </Link>{' '}
                        </>
                      ) : (
                        <>
                          <Link to={`/rentals/${order.orderNumber}`}>See details</Link>{' '}
                        </>
                      )}
                      {order.canCancel && (
                        <button
                          className="btn btn--quiet"
                          type="button"
                          disabled={isBusy}
                          onClick={() => void handleCancel(order.id)}
                        >
                          Cancel order
                        </button>
                      )}
                    </span>
                    <b className="num" style={{ fontSize: '1.25rem' }}>
                      {formatLei(order.totalAmount)}
                    </b>
                  </div>
                </article>
              )
            })}
          </div>
        )}
      </div>
    </div>
  )
}
