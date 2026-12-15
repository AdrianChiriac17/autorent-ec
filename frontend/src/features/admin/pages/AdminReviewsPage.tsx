import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Button } from '../../../components/Button'
import { Spinner } from '../../../components/Spinner'
import { StatusChip } from '../../../components/StatusChip'
import { Switch } from '../../../components/Switch'
import { ApiError } from '../../../lib/http'
import { formatShortDate } from '../../cart/utils/format'
import { reviewsApi } from '../../reviews/api/reviewsApi'
import type { AdminReview } from '../../reviews/types'
import type { PagedResult } from '../types'

type VisibilityTab = 'all' | 'visible' | 'hidden'
const PAGE_SIZE = 20

function parseTab(raw: string | null): VisibilityTab {
  if (raw === 'visible' || raw === 'hidden') return raw
  return 'all'
}

export function AdminReviewsPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number(params.get('page')) || 1)
  const tab = parseTab(params.get('visibility'))
  const search = params.get('q') ?? ''

  const [searchInput, setSearchInput] = useState(search)
  const [data, setData] = useState<PagedResult<AdminReview> | null>(null)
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
        if (trimmed) next.set('q', trimmed)
        else next.delete('q')
        next.delete('page')
        setParams(next, { replace: true })
      }
    }, 300)
    return () => clearTimeout(handle)
  }, [searchInput, search, params, setParams])

  useEffect(() => {
    const controller = new AbortController()
    const isHidden = tab === 'all' ? undefined : tab === 'hidden'

    reviewsApi
      .listAdmin(
        { page, pageSize: PAGE_SIZE, isHidden, search: search || undefined },
        controller.signal,
      )
      .then((result) => {
        setData(result)
        setError(null)
        setLoadedKey(queryKey)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load reviews.')
        setLoadedKey(queryKey)
      })

    return () => controller.abort()
  }, [page, tab, search, queryKey])

  const isLoading = loadedKey !== queryKey && !error

  function selectTab(nextTab: VisibilityTab) {
    const next = new URLSearchParams(params)
    if (nextTab === 'all') next.delete('visibility')
    else next.set('visibility', nextTab)
    next.delete('page')
    setParams(next)
  }

  function goToPage(nextPage: number) {
    const next = new URLSearchParams(params)
    next.set('page', String(nextPage))
    setParams(next)
  }

  async function handleToggleVisibility(review: AdminReview) {
    setSavingId(review.id)
    setRowError(null)
    try {
      const updated = await reviewsApi.setVisibility(review.id, !review.isHidden)
      setData((prev) => {
        if (!prev) return prev
        const removeFromCurrentTab =
          (tab === 'visible' && updated.isHidden) || (tab === 'hidden' && !updated.isHidden)
        const nextItems = removeFromCurrentTab
          ? prev.items.filter((r) => r.id !== updated.id)
          : prev.items.map((r) => (r.id === updated.id ? updated : r))
        return { ...prev, items: nextItems }
      })
    } catch (err: unknown) {
      setRowError({
        id: review.id,
        message: err instanceof ApiError ? err.message : 'Could not update review visibility.',
      })
    } finally {
      setSavingId(null)
    }
  }

  return (
    <div className="page">
      <div className="wrap">
        <div className="row row--between">
          <h1>Reviews</h1>
          {data && (
            <p className="muted" style={{ margin: 0 }}>
              {data.totalCount} {data.totalCount === 1 ? 'review' : 'reviews'}
            </p>
          )}
        </div>

        <div className="row row--between" style={{ margin: '20px 0' }}>
          <div className="tabs">
            <button type="button" aria-pressed={tab === 'all'} onClick={() => selectTab('all')}>
              All
            </button>
            <button type="button" aria-pressed={tab === 'visible'} onClick={() => selectTab('visible')}>
              Visible
            </button>
            <button type="button" aria-pressed={tab === 'hidden'} onClick={() => selectTab('hidden')}>
              Hidden
            </button>
          </div>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder="Model, author or booking ref"
            aria-label="Search reviews"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
          />
        </div>

        {isLoading && <Spinner label="Loading reviews…" />}
        {error && <Alert>{error}</Alert>}

        {data && data.items.length > 0 && (
          <>
            <div className="slip tablewrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>Model</th>
                    <th>Author</th>
                    <th>Rating</th>
                    <th>Comment</th>
                    <th>Rental</th>
                    <th>Status</th>
                    <th>Hidden</th>
                  </tr>
                </thead>
                <tbody>
                  {data.items.map((review) => (
                    <tr key={review.id}>
                      <td>
                        <Link to={`/models/${review.carModelId}`}>
                          {review.brandName} {review.modelName}
                        </Link>
                      </td>
                      <td>
                        <div>{review.authorName}</div>
                        <div className="fine" style={{ margin: 0 }}>
                          {review.authorEmail}
                        </div>
                      </td>
                      <td>
                        <span className="stars" aria-label={`${review.rating} of 5 stars`}>
                          {'★'.repeat(review.rating)}
                          {'☆'.repeat(5 - review.rating)}
                        </span>
                      </td>
                      <td style={{ maxWidth: 320 }}>
                        {review.comment ?? <span className="muted">No written comment</span>}
                      </td>
                      <td>
                        <div>{review.bookingReference}</div>
                        <div className="fine" style={{ margin: 0 }}>
                          {formatShortDate(review.rentalEndDate)}
                        </div>
                      </td>
                      <td>
                        <StatusChip tone={review.isHidden ? 'no' : 'paid'}>
                          {review.isHidden ? 'Hidden' : 'Visible'}
                        </StatusChip>
                      </td>
                      <td>
                        <Switch
                          label={`Hide review ${review.id}`}
                          checked={review.isHidden}
                          disabled={savingId === review.id}
                          onChange={() => void handleToggleVisibility(review)}
                        />
                        {rowError?.id === review.id && (
                          <div className="fine" style={{ color: 'var(--stamp-red)', marginTop: 4 }}>
                            {rowError.message}
                          </div>
                        )}
                      </td>
                    </tr>
                  ))}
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
            <h3>No review matches</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              Customer reviews submitted after completed rentals will appear here for moderation.
            </p>
          </div>
        )}
      </div>
    </div>
  )
}
