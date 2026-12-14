import { useState } from 'react'
import { Link } from 'react-router'
import { KeyTag } from '../../../components/KeyTag'
import { StatusChip } from '../../../components/StatusChip'
import { formatLei, type CustomerOrderTab } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

type TabValue = 'all' | CustomerOrderTab

const TABS: readonly { value: TabValue; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'upcoming', label: 'Upcoming' },
  { value: 'road', label: 'On the road' },
  { value: 'past', label: 'Past' },
]

export function RentalsPage() {
  const { customerOrders, cancelCustomerOrder } = useMockStore()
  const [activeTab, setActiveTab] = useState<TabValue>('all')

  const shown = customerOrders.filter((order) => activeTab === 'all' || order.tab === activeTab)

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

        {shown.length === 0 ? (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>Nothing here</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              No rental matches this tab. <Link to="/catalog">Browse cars</Link>
            </p>
          </div>
        ) : (
          <div className="stack">
            {shown.map((order) => (
              <article key={order.orderNumber} className="rental slip">
                <div className="row row--between">
                  <h2 style={{ fontSize: '1.25rem' }}>
                    <Link to={`/rentals/${order.orderNumber}`} style={{ color: 'inherit' }}>
                      Order {order.orderNumber}
                    </Link>
                  </h2>
                  <StatusChip tone={order.chipTone}>{order.statusLabel}</StatusChip>
                </div>
                <p className="muted" style={{ margin: '4px 0 0' }}>
                  {order.summaryLine}
                </p>
                <ul className="rental__cars">
                  {order.items.map((item) => (
                    <li key={item.plate}>
                      <KeyTag label={item.plate} size="sm" /> {item.modelName}{' '}
                      <span className="muted">{item.dateRangeShort}</span>
                    </li>
                  ))}
                </ul>
                <div className="row row--between">
                  <span>
                    {order.statusLabel === 'Awaiting payment' ? (
                      <>
                        <Link className="btn btn--primary" to={`/orders/${order.orderNumber}/placed`}>
                          Pay now
                        </Link>{' '}
                      </>
                    ) : (
                      <>
                        <Link to={`/rentals/${order.orderNumber}`}>
                          {order.statusLabel === 'Returned' ? 'See details and write a review' : 'See details'}
                        </Link>{' '}
                      </>
                    )}
                    {order.canCancel && (
                      <button
                        className="btn btn--quiet"
                        type="button"
                        onClick={() => cancelCustomerOrder(order.orderNumber)}
                      >
                        Cancel order
                      </button>
                    )}
                  </span>
                  <b className="num" style={{ fontSize: '1.25rem' }}>
                    {formatLei(order.total)}
                  </b>
                </div>
              </article>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
