import { useState } from 'react'
import { Link } from 'react-router'
import { KeyTag } from '../../../components/KeyTag'
import { StatusChip, type ChipTone } from '../../../components/StatusChip'
import { formatLei, type AdminOrderStatus } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

type OrderFilterTab = 'all' | AdminOrderStatus

const TABS: readonly { value: OrderFilterTab; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'new', label: 'New' },
  { value: 'paid', label: 'Paid' },
  { value: 'handed', label: 'Handed over' },
  { value: 'returned', label: 'Returned' },
  { value: 'cancelled', label: 'Cancelled' },
]

const STATUS_META: Record<AdminOrderStatus, { label: string; tone: ChipTone }> = {
  new: { label: 'New', tone: 'wait' },
  paid: { label: 'Paid', tone: 'paid' },
  handed: { label: 'Handed over', tone: 'road' },
  returned: { label: 'Returned', tone: 'default' },
  cancelled: { label: 'Cancelled', tone: 'no' },
}

export function AdminOrdersPage() {
  const { adminOrders, updateAdminOrderStatus } = useMockStore()
  const [tab, setTab] = useState<OrderFilterTab>('all')
  const [search, setSearch] = useState('')

  const q = search.trim().toLowerCase()
  const filtered = adminOrders.filter((order) => {
    const matchesTab = tab === 'all' || order.status === tab
    const matchesQuery =
      !q ||
      order.orderNumber.toLowerCase().includes(q) ||
      order.customer.toLowerCase().includes(q) ||
      order.plates.some((p) => p.toLowerCase().includes(q))
    return matchesTab && matchesQuery
  })

  return (
    <div className="page">
      <div className="wrap">
        <h1>Orders</h1>
        <div className="row row--between" style={{ margin: '20px 0' }}>
          <div className="tabs">
            {TABS.map((t) => (
              <button
                key={t.value}
                type="button"
                aria-pressed={tab === t.value}
                onClick={() => setTab(t.value)}
              >
                {t.label}
              </button>
            ))}
          </div>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder="Order number, name or plate"
            aria-label="Search orders"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        <div className="slip tablewrap">
          <table className="table">
            <thead>
              <tr>
                <th>Order</th>
                <th>Customer</th>
                <th>Cars</th>
                <th>Dates</th>
                <th className="r">Total</th>
                <th>Payment</th>
                <th>Status</th>
                <th>Change to</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((order) => {
                const meta = STATUS_META[order.status]
                return (
                  <tr key={order.orderNumber}>
                    <td>
                      <Link to={`/rentals/${order.orderNumber}`}>{order.orderNumber}</Link>
                    </td>
                    <td>{order.customer}</td>
                    <td>
                      <span className="row" style={{ gap: 6 }}>
                        {order.plates.map((plate) => (
                          <KeyTag key={plate} label={plate} size="sm" />
                        ))}
                      </span>
                    </td>
                    <td>{order.dates}</td>
                    <td className="r">{formatLei(order.total)}</td>
                    <td>{order.payment}</td>
                    <td>
                      <StatusChip tone={meta.tone}>{meta.label}</StatusChip>
                    </td>
                    <td>
                      <select
                        className="select"
                        aria-label={`Status of order ${order.orderNumber}`}
                        value={order.status}
                        onChange={(e) => updateAdminOrderStatus(order.orderNumber, e.target.value as AdminOrderStatus)}
                      >
                        <option value="new">New</option>
                        <option value="paid">Paid</option>
                        <option value="handed">Handed over</option>
                        <option value="returned">Returned</option>
                        <option value="cancelled">Cancelled</option>
                      </select>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>

        {filtered.length === 0 && (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>No order matches</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              Try another status or a shorter search.
            </p>
          </div>
        )}

        <p className="fine">
          &ldquo;Handed over&rdquo; and &ldquo;Returned&rdquo; are the course statuses Shipped and Delivered. Only a
          confirmed card payment can set Payment to Paid.
        </p>
      </div>
    </div>
  )
}
