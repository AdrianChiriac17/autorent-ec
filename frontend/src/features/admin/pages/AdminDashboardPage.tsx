import { Link } from 'react-router'
import { KeyTag } from '../../../components/KeyTag'
import { DASHBOARD_DATA } from '../../../data/mockData'

export function AdminDashboardPage() {
  return (
    <div className="page">
      <div className="wrap">
        <h1>Dashboard</h1>
        <p className="muted" style={{ marginTop: 8 }}>
          {DASHBOARD_DATA.dateLabel}
        </p>

        <div className="stats" style={{ marginTop: 20 }}>
          {DASHBOARD_DATA.stats.map((stat) => (
            <div key={stat.label} className="stat slip">
              <span className="muted">{stat.label}</span>
              <b>{stat.value}</b>
              <span className="muted">{stat.sub}</span>
            </div>
          ))}
        </div>

        <div className="two band">
          <section className="slip slip--pad">
            <h2 style={{ marginBottom: 4 }}>Paid orders per week</h2>
            <p className="muted">Thousands of lei, week starting on the date shown. This week is still running.</p>
            <div
              className="bars"
              role="img"
              aria-label="Paid per week, from 8.1 thousand lei in late September to 14.6 thousand in early November"
            >
              {DASHBOARD_DATA.weeklyBars.map((bar) => (
                <div key={bar.date}>
                  <span className="num">{bar.amount}</span>
                  <i style={{ height: bar.height }} />
                  {bar.date}
                </div>
              ))}
            </div>
          </section>

          <section className="slip slip--pad">
            <h2 style={{ marginBottom: 10 }}>Today at the counter</h2>
            <table className="table">
              <tbody>
                {DASHBOARD_DATA.counterToday.map((item) => (
                  <tr key={`${item.time}-${item.plate}`}>
                    <td>{item.time}</td>
                    <td>
                      {item.action} <KeyTag label={item.plate} size="sm" />
                    </td>
                    <td>{item.customer}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            <p style={{ margin: '12px 0 0' }}>
              <Link to="/admin/orders">Go to orders</Link>
            </p>
          </section>
        </div>

        <section className="band slip slip--pad">
          <h2 style={{ marginBottom: 10 }}>Models that earn the most this month</h2>
          <div className="tablewrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Model</th>
                  <th className="r">Rentals</th>
                  <th className="r">Days rented</th>
                  <th className="r">Paid</th>
                  <th className="r">Rating</th>
                </tr>
              </thead>
              <tbody>
                {DASHBOARD_DATA.topModels.map((row) => (
                  <tr key={row.model}>
                    <td>{row.model}</td>
                    <td className="r">{row.rentals}</td>
                    <td className="r">{row.days}</td>
                    <td className="r">{row.paid}</td>
                    <td className="r">{row.rating}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      </div>
    </div>
  )
}
