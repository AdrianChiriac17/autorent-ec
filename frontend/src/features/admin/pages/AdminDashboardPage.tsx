import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { formatLei, formatShortDate, formatShortDateTime } from '../../cart/utils/format'
import { adminDashboardApi } from '../api/adminDashboardApi'
import type { AdminDashboard } from '../types'

function formatBarLabel(amount: number): string {
  if (amount <= 0) return '0'
  if (amount >= 1000) return `${(amount / 1000).toFixed(1)}k`
  return String(Math.round(amount))
}

function formatWeekDate(iso: string): string {
  const date = new Date(iso)
  return date.toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })
}

export function AdminDashboardPage() {
  const [dashboard, setDashboard] = useState<AdminDashboard | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    adminDashboardApi
      .get(controller.signal)
      .then((data) => {
        setDashboard(data)
        setError(null)
        setLoading(false)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load dashboard metrics.')
        setLoading(false)
      })
    return () => controller.abort()
  }, [])

  if (loading) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading dashboard…" />
        </div>
      </div>
    )
  }

  if (error || !dashboard) {
    return (
      <div className="page">
        <div className="wrap">
          <h1>Dashboard</h1>
          <Alert>{error ?? 'Dashboard data is unavailable.'}</Alert>
        </div>
      </div>
    )
  }

  const maxWeekly = Math.max(...dashboard.weeklyRevenue.map((w) => w.revenue), 1)
  const stats = [
    {
      label: 'Paid revenue (30d)',
      value: formatLei(dashboard.revenueLast30Days),
      sub: `${formatLei(dashboard.totalPaidRevenue)} all-time · ${dashboard.paidOrdersCount} paid`,
    },
    {
      label: 'On the road now',
      value: String(dashboard.activeRentalsCount),
      sub: `${dashboard.confirmedUpcomingCount} confirmed upcoming`,
    },
    {
      label: 'Fleet ready',
      value: `${dashboard.availableCarsCount} / ${dashboard.totalCarsCount}`,
      sub: `${dashboard.inMaintenanceCarsCount} in maintenance`,
    },
    {
      label: 'Awaiting payment',
      value: String(dashboard.pendingOrdersCount),
      sub: `${dashboard.totalUsersCount} registered accounts`,
    },
  ]

  return (
    <div className="page">
      <div className="wrap">
        <div className="row row--between">
          <div>
            <h1>Dashboard</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Live snapshot · {formatShortDate(dashboard.generatedAtUtc)}
            </p>
          </div>
          <span className="row">
            <Link className="btn" to="/admin/orders">
              Manage orders
            </Link>
            <Link className="btn btn--primary" to="/admin/fleet">
              Manage fleet
            </Link>
          </span>
        </div>

        <div className="stats" style={{ marginTop: 20 }}>
            {
              stats.map((stat) => (
                <div key={stat.label} className="stat slip">
                  <span className="muted">{stat.label}</span>
                  <b>{stat.value}</b>
                  <span className="muted">{stat.sub}</span>
                </div>
              ))
            }
        </div>

        <div className="two band">
          <section className="slip slip--pad">
            <h2 style={{ marginBottom: 4 }}>Paid orders per week</h2>
              <p className="muted">Last 8 weeks of Stripe-confirmed revenue (RON). Current week is still running.</p>
              <div className="bars" role="img" aria-label="Weekly paid revenue chart across the last 8 weeks">
                {dashboard.weeklyRevenue.map((bar) => {
                  const pct = bar.revenue > 0 ? Math.max(8, Math.round((bar.revenue / maxWeekly) * 100)) : 2
                  return (
                    <div key={bar.weekStartUtc}>
                      <span className="num">{formatBarLabel(bar.revenue)}</span>
                      <i style={{ height: `${pct}%` }} />
                      {formatWeekDate(bar.weekStartUtc)}
                    </div>
                  )
                })}
              </div>
          </section>

          <section className="slip slip--pad">
            <h2 style={{ marginBottom: 10 }}>Upcoming at the counter (next 7 days)</h2>
            {dashboard.upcomingCounterEvents.length === 0 ? (
              <p className="muted">No pick-ups or returns scheduled in the next 7 days.</p>
            ) : (
              <div className="tablewrap">
                <table className="table">
                  <tbody>
                    {dashboard.upcomingCounterEvents.map((item) => (
                      <tr key={`${item.orderNumber}-${item.licensePlate}-${item.action}`}>
                        <td>{formatShortDateTime(item.scheduledAtUtc)}</td>
                        <td>
                          {item.action} <KeyTag label={item.licensePlate} size="sm" />
                        </td>
                        <td>
                          <Link to={`/rentals/${item.orderNumber}`}>{item.customerName}</Link>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            <p style={{ margin: '12px 0 0' }}>
              <Link to="/admin/orders">Go to orders</Link>
            </p>
          </section>
        </div>

        <section className="band slip slip--pad">
          <h2 style={{ marginBottom: 10 }}>Top earning models</h2>
          {dashboard.topModels.length === 0 ? (
            <p className="muted">Paid rentals will populate top earning models here automatically.</p>
          ) : (
            <div className="tablewrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>Model</th>
                    <th className="r">Rentals</th>
                    <th className="r">Days rented</th>
                    <th className="r">Paid revenue</th>
                    <th className="r">Rating</th>
                  </tr>
                </thead>
                <tbody>
                  {dashboard.topModels.map((row) => (
                    <tr key={row.carModelId}>
                      <td>
                        <b>{row.modelName}</b>
                      </td>
                      <td className="r">{row.rentalsCount}</td>
                      <td className="r">{row.daysRented}</td>
                      <td className="r">{formatLei(row.revenue)}</td>
                      <td className="r">{row.averageRating !== null ? `${row.averageRating.toFixed(1)} ★` : '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
          </div>
          )}
        </section>
      </div>
    </div>
  )
}
