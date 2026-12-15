import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { StatusChip, type ChipTone } from '../../../components/StatusChip'
import { ApiError } from '../../../lib/http'
import { formatLei, formatShortDate } from '../../cart/utils/format'
import { adminOrdersApi } from '../api/adminOrdersApi'
import type { AdminOrderSummary, OrderStatusValue, PagedResult } from '../types'

type OrderFilterTab = 'All' | OrderStatusValue

const PAGE_SIZE = 20

const TABS: readonly { value: OrderFilterTab; label: string }[] = [
  { value: 'All', label: 'All' },
  { value: 'New', label: 'New' },
  { value: 'Paid', label: 'Paid' },
  { value: 'Shipped', label: 'Handed over' },
  { value: 'Delivered', label: 'Returned' },
  { value: 'Cancelled', label: 'Cancelled' },
]

const STATUS_META: Record<OrderStatusValue, { label: string; tone: ChipTone }> = {
  New: { label: 'New', tone: 'wait' },
  Paid: { label: 'Paid', tone: 'paid' },
  Shipped: { label: 'Handed over', tone: 'road' },
  Delivered: { label: 'Returned', tone: 'default' },
  Cancelled: { label: 'Cancelled', tone: 'no' },
}

function parseTab(raw: string | null): OrderFilterTab {
  if (raw === 'New' || raw === 'Paid' || raw === 'Shipped' || raw === 'Delivered' || raw === 'Cancelled') {
    return raw
  }
  return 'All'
}

function formatDateRange(order: AdminOrderSummary): string {
  if (order.items.length === 0) {
    return formatShortDate(order.createdAt)
  }
  const starts = order.items.map((i) => i.startDate).sort()
  const ends = order.items.map((i) => i.endDate).sort()
  return `${formatShortDate(starts[0]!)} – ${formatShortDate(ends[ends.length - 1]!)}`
}

export function AdminOrdersPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const tab = parseTab(params.get('status'))
  const search = params.get('q') ?? ''

  const [searchInput, setSearchInput] = useState(search)
  const [data, setData] = useState<PagedResult<AdminOrderSummary> | null>(null)
  const [loadedKey, setLoadedKey] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [savingId, setSavingId] = useState<number | null>(null)
  const [rowError, setRowError] = useState<{ id: number; message: string } | null>(null)

  const queryKey = `${page}|${tab}|${search}`

  useEffect(() => {
    const handle = setTimeout(() => {
      const trimmed = searchInput.trim()
      if (trimmed !== search) {
        const next = new URLSearchParams(params)
        if (trimmed) {
          next.set('q', trimmed)
        } else {
          next.delete('q')
        }
        next.delete('page')
        setParams(next, { replace: true })
      }
    }, 300)
    return () => clearTimeout(handle)
  }, [searchInput, search, params, setParams])

  useEffect(() => {
    const controller = new AbortController()
    adminOrdersApi
      .list(
        {
          page,
          pageSize: PAGE_SIZE,
          status: tab === 'All' ? undefined : tab,
          search: search || undefined,
        },
        controller.signal,
      )
      .then((result) => {
        setData(result)
        setError(null)
        setLoadedKey(queryKey)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load orders.')
        setLoadedKey(queryKey)
      })

    return () => controller.abort()
  }, [page, tab, search, queryKey])

  const isLoading = loadedKey !== queryKey && !error

  function selectTab(nextTab: OrderFilterTab) {
    const next = new URLSearchParams(params)
    if (nextTab === 'All') {
      next.delete('status')
    } else {
      next.set('status', nextTab)
    }
    next.delete('page')
    setParams(next)
  }

  function goToPage(nextPage: number) {
    const next = new URLSearchParams(params)
    next.set('page', String(nextPage))
    setParams(next)
  }

  async function handleStatusChange(order: AdminOrderSummary, nextStatus: OrderStatusValue) {
    if (nextStatus === order.status) return
    setSavingId(order.id)
    setRowError(null)
    try {
      const updated = await adminOrdersApi.updateStatus(order.id, nextStatus)
      setData((prev) => {
        if (!prev) return prev
        const nextItems =
          tab !== 'All' && updated.status !== tab
            ? prev.items.filter((item) => item.id !== updated.id)
            : prev.items.map((item) => (item.id === updated.id ? updated : item))
        return { ...prev, items: nextItems }
      })
    } catch (err: unknown) {
      setRowError({
        id: order.id,
        message: err instanceof ApiError ? err.message : 'Could not update order status.',
      })
    } finally {
      setSavingId(null)
    }
  }

  return (
    <div className="page">
      <div className="wrap">
        <div className="row row--between">
          <h1>Orders</h1>
          {data && (
            <p className="muted" style={{ margin: 0 }}>
              {data.totalCount} {data.totalCount === 1 ? 'order' : 'orders'}
            </p>
          )}
        </div>

        <div className="row row--between" style={{ margin: '20px 0' }}>
          <div className="tabs">
            {TABS.map((t) => (
              <button
                key={t.value}
                type="button"
                aria-pressed={tab === t.value}
                onClick={() => selectTab(t.value)}
              >
                {t.label}
              </button>
            ))}
          </div>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder="Order number, customer or plate"
            aria-label="Search orders"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>

        {isLoading && <Spinner label="Loading orders…" />}
        {error && <Alert>{error}</Alert>}

        {data && data.items.length > 0 && (
          <>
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
                  {data.items.map((order) => {
                    const meta = STATUS_META[order.status] ?? { label: order.status, tone: 'default' as ChipTone }
                    const hasTransitions = order.allowedNextStatuses.length > 0
                    const isSaving = savingId === order.id
                    return (
                      <tr key={order.id}>
                        <td>
                          <Link to={`/rentals/${order.orderNumber}`}>{order.orderNumber}</Link>
                        </td>
                        <td>
                          <div>{order.customerName}</div>
                          <div className="fine" style={{ margin: 0 }}>
                            {order.customerEmail}
                          </div>
                        </td>
                        <td>
                          <span className="row" style={{ gap: 6 }}>
                            {order.items.map((item) => (
                              <KeyTag key={item.id} label={item.licensePlate} size="sm" />
                            ))}
                          </span>
                        </td>
                        <td>{formatDateRange(order)}</td>
                        <td className="r">{formatLei(order.totalAmount)}</td>
                        <td>{order.paymentStatus}</td>
                        <td>
                          <StatusChip tone={meta.tone}>{meta.label}</StatusChip>
                        </td>
                        <td>
                          {hasTransitions ? (
                            <select
                              className="select"
                              aria-label={`Status of order ${order.orderNumber}`}
                              value={order.status}
                              disabled={isSaving}
                              onChange={(e) => void handleStatusChange(order, e.target.value as OrderStatusValue)}
                            >
                              <option value={order.status}>{meta.label}</option>
                              {order.allowedNextStatuses.map((next) => (
                                <option key={next} value={next}>
                                  {STATUS_META[next]?.label ?? next}
                                </option>
                              ))}
                            </select>
                          ) : (
                            <span className="muted">Final</span>
                          )}
                          {rowError?.id === order.id && (
                            <div className="fine" style={{ color: 'var(--stamp-red)', marginTop: 4 }}>
                              {rowError.message}
                            </div>
                          )}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>

            {data.totalPages > 1 && (
              <nav aria-label="Pagination" className="pager">
                <span className="muted">
                  Page {data.page} of {data.totalPages}
                </span>
                <div className="row">
                  <Button variant="secondary" disabled={page <= 1} onClick={() => goToPage(page - 1)}>
                    ← Previous
                  </Button>
                  <Button variant="secondary" disabled={page >= data.totalPages} onClick={() => goToPage(page + 1)}>
                    Next →
                  </Button>
                </div>
              </nav>
            )}
          </>
        )}

        {!isLoading && !error && data && data.items.length === 0 && (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>No order matches</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              Try another status filter or clear your search.
            </p>
          </div>
        )}

        <p className="fine">
          &ldquo;Handed over&rdquo; and &ldquo;Returned&rdquo; correspond to Shipped (reservation Active) and Delivered
          (reservation Completed). Only a verified Stripe webhook can mark Payment as Paid.
        </p>
      </div>
    </div>
  )
}
