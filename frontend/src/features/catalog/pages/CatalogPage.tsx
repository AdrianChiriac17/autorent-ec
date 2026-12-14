import { useEffect, useMemo, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { catalogApi } from '../api/catalogApi'
import { ModelCard } from '../components/ModelCard'
import type { CarBrand, CarModelSummary, FeatureDefinition, FeatureGroupName, PagedResult } from '../types'
import { calculateRentalDays, localInputToIsoUtc, parseFeatureIdList } from '../utils/dates'

const FEATURE_GROUPS: ReadonlyArray<{ group: FeatureGroupName; label: string }> = [
  { group: 'Transmission', label: 'Gearbox' },
  { group: 'Engine', label: 'Engine' },
  { group: 'Comfort', label: 'Comfort' },
  { group: 'Assistance', label: 'Driver assistance' },
]

const PAGE_SIZE = 12

type LoadState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; data: PagedResult<CarModelSummary> }

type LoadedResult = { key: string; state: Exclude<LoadState, { status: 'loading' }> }

export function CatalogPage() {
  const { brandId: routeBrandId } = useParams<{ brandId?: string }>()
  const [params, setParams] = useSearchParams()

  const page = Math.max(1, Number(params.get('page')) || 1)
  const search = params.get('q') ?? ''
  const selectedBrandId = routeBrandId ? Number(routeBrandId) : Number(params.get('brandId')) || undefined
  const minPrice = params.get('minPrice') ?? ''
  const maxPrice = params.get('maxPrice') ?? ''
  const startDate = params.get('startDate') ?? ''
  const endDate = params.get('endDate') ?? ''
  const onlyAvailable = params.get('onlyAvailable') === 'true'
  const sort = params.get('sort') ?? 'priceAsc'
  const selectedFeatureIds = useMemo(() => parseFeatureIdList(params.get('featureIds')), [params])

  const [searchInput, setSearchInput] = useState(search)
  const [brands, setBrands] = useState<CarBrand[]>([])
  const [features, setFeatures] = useState<FeatureDefinition[]>([])
  const [loaded, setLoaded] = useState<LoadedResult | null>(null)
  const [editingDates, setEditingDates] = useState(false)
  const [filtersOpen, setFiltersOpen] = useState(() =>
    typeof window !== 'undefined' && window.matchMedia ? !window.matchMedia('(max-width: 960px)').matches : true,
  )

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
    Promise.all([
      catalogApi.listBrands(controller.signal),
      catalogApi.listFeatureDefinitions(controller.signal),
    ])
      .then(([brandRows, featureRows]) => {
        setBrands(brandRows)
        setFeatures(featureRows)
      })
      .catch(() => {
        // Metadata fallback is non-blocking; main catalog request surfaces actionable errors.
      })
    return () => controller.abort()
  }, [])

  const dateRangeValid = !startDate || !endDate || startDate < endDate
  const isoStart = dateRangeValid && startDate && endDate ? localInputToIsoUtc(startDate) : undefined
  const isoEnd = dateRangeValid && startDate && endDate ? localInputToIsoUtc(endDate) : undefined

  const featureKey = selectedFeatureIds.join(',')
  const requestKey = `${page}|${search}|${selectedBrandId ?? ''}|${minPrice}|${maxPrice}|${isoStart ?? ''}|${isoEnd ?? ''}|${onlyAvailable}|${featureKey}|${sort}`

  useEffect(() => {
    if (!dateRangeValid) {
      return
    }

    const controller = new AbortController()

    catalogApi
      .listModels(
        {
          page,
          pageSize: PAGE_SIZE,
          search: search || undefined,
          brandId: selectedBrandId,
          minPrice: minPrice ? Number(minPrice) : undefined,
          maxPrice: maxPrice ? Number(maxPrice) : undefined,
          startDate: isoStart,
          endDate: isoEnd,
          onlyAvailable,
          featureIds: selectedFeatureIds,
          sort,
        },
        controller.signal,
      )
      .then((data) => setLoaded({ key: requestKey, state: { status: 'ready', data } }))
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') return
        const message = error instanceof ApiError ? error.message : 'Failed to load catalog.'
        setLoaded({ key: requestKey, state: { status: 'error', message } })
      })

    return () => controller.abort()
  }, [page, search, selectedBrandId, minPrice, maxPrice, isoStart, isoEnd, onlyAvailable, selectedFeatureIds, sort, dateRangeValid, requestKey])

  const loadState: LoadState = !dateRangeValid
    ? { status: 'error', message: 'Return date must be after pick-up date.' }
    : loaded?.key === requestKey
      ? loaded.state
      : { status: 'loading' }

  function updateParam(updater: (next: URLSearchParams) => void) {
    const next = new URLSearchParams(params)
    updater(next)
    next.delete('page')
    setParams(next)
  }

  function setExclusiveFeature(group: FeatureGroupName, chosenId: number | null) {
    const groupIds = new Set(features.filter((f) => f.featureGroup === group).map((f) => f.id))
    const remaining = selectedFeatureIds.filter((id) => !groupIds.has(id))
    if (chosenId !== null) remaining.push(chosenId)
    updateParam((next) => {
      if (remaining.length > 0) next.set('featureIds', remaining.join(','))
      else next.delete('featureIds')
    })
  }

  function toggleMultiFeature(id: number) {
    const exists = selectedFeatureIds.includes(id)
    const updated = exists ? selectedFeatureIds.filter((x) => x !== id) : [...selectedFeatureIds, id]
    updateParam((next) => {
      if (updated.length > 0) next.set('featureIds', updated.join(','))
      else next.delete('featureIds')
    })
  }

  function clearAllFilters() {
    setSearchInput('')
    setParams({})
  }

  function goToPage(target: number) {
    const next = new URLSearchParams(params)
    if (target <= 1) next.delete('page')
    else next.set('page', String(target))
    setParams(next)
  }

  const activeBrand = brands.find((b) => b.id === selectedBrandId)
  const rentalDays = startDate && endDate ? calculateRentalDays(startDate, endDate) : 0
  const hasFilters = Boolean(
    search ||
      (!routeBrandId && selectedBrandId) ||
      minPrice ||
      maxPrice ||
      startDate ||
      endDate ||
      onlyAvailable ||
      selectedFeatureIds.length > 0,
  )

  const selectedFeatureObjects = features.filter((f) => selectedFeatureIds.includes(f.id))

  return (
    <>
      <div className="dates">
        <div className="wrap dates__row">
          <div className="field-read">
            <small>Pick-up</small>
            <b>{startDate ? startDate.replace('T', ' ') : 'Any date'}</b>
          </div>
          <div className="field-read">
            <small>Return</small>
            <b>{endDate ? endDate.replace('T', ' ') : 'Any date'}</b>
          </div>
          {rentalDays > 0 && (
            <div className="field-read">
              <small>Length</small>
              <b>
                {rentalDays} {rentalDays === 1 ? 'day' : 'days'}
              </b>
            </div>
          )}
          <button className="btn" type="button" onClick={() => setEditingDates((v) => !v)}>
            {editingDates ? 'Close dates' : 'Change dates'}
          </button>
        </div>
        {editingDates && (
          <div className="wrap" style={{ paddingBottom: 16 }}>
            <div className="cols2" style={{ maxWidth: 560, alignItems: 'end' }}>
              <div className="field">
                <label htmlFor="cat-from">Pick-up</label>
                <input
                  id="cat-from"
                  type="datetime-local"
                  className="input"
                  value={startDate}
                  onChange={(e) =>
                    updateParam((next) => {
                      if (e.target.value) next.set('startDate', e.target.value)
                      else next.delete('startDate')
                    })
                  }
                />
              </div>
              <div className="field">
                <label htmlFor="cat-to">Return</label>
                <input
                  id="cat-to"
                  type="datetime-local"
                  className="input"
                  value={endDate}
                  onChange={(e) =>
                    updateParam((next) => {
                      if (e.target.value) next.set('endDate', e.target.value)
                      else next.delete('endDate')
                    })
                  }
                />
              </div>
            </div>
          </div>
        )}
      </div>

      <div className="page">
        <div className="wrap">
          <div className="catalog__head">
            <div>
              <h1>{activeBrand ? `${activeBrand.name} models` : 'Cars in Craiova'}</h1>
              <p className="muted" style={{ marginTop: 8 }}>
                {loadState.status === 'ready'
                  ? `${loadState.data.totalCount} ${loadState.data.totalCount === 1 ? 'model' : 'models'}, up to ${PAGE_SIZE} per page. You choose the exact car, down to its number plate.`
                  : 'Browse models, filter by equipment, and pick an exact car.'}
              </p>
            </div>
            {brands.length > 0 && (
              <nav aria-label="Brands" className="tabs">
                <Link
                  to="/catalog"
                  className="btn"
                  style={!selectedBrandId ? { background: 'var(--ink)', color: '#fff' } : undefined}
                >
                  All brands
                </Link>
                {brands.map((brand) => (
                  <Link
                    key={brand.id}
                    to={`/brands/${brand.id}`}
                    className="btn"
                    style={selectedBrandId === brand.id ? { background: 'var(--ink)', color: '#fff' } : undefined}
                  >
                    {brand.name} ({brand.modelCount})
                  </Link>
                ))}
              </nav>
            )}
          </div>

          <div className="catalog">
            <details
              className="filters slip"
              open={filtersOpen}
              onToggle={(e) => setFiltersOpen(e.currentTarget.open)}
            >
              <summary>Filters {selectedFeatureIds.length > 0 ? `(${selectedFeatureIds.length} applied)` : ''}</summary>
              <div>
                <form onSubmit={(e) => e.preventDefault()}>
                  {!routeBrandId && brands.length > 0 && (
                    <fieldset>
                      <legend>Brand</legend>
                      <select
                        aria-label="Filter by brand"
                        className="select"
                        value={selectedBrandId ?? ''}
                        onChange={(e) =>
                          updateParam((next) => {
                            if (e.target.value) next.set('brandId', e.target.value)
                            else next.delete('brandId')
                          })
                        }
                      >
                        <option value="">All brands</option>
                        {brands.map((b) => (
                          <option key={b.id} value={b.id}>
                            {b.name} ({b.modelCount})
                          </option>
                        ))}
                      </select>
                    </fieldset>
                  )}

                  <fieldset>
                    <legend>Price per day, lei</legend>
                    <div className="range">
                      <input
                        className="input"
                        type="number"
                        min={0}
                        placeholder="Min"
                        aria-label="Lowest price per day"
                        value={minPrice}
                        onChange={(e) =>
                          updateParam((next) => {
                            if (e.target.value) next.set('minPrice', e.target.value)
                            else next.delete('minPrice')
                          })
                        }
                      />
                      <span>to</span>
                      <input
                        className="input"
                        type="number"
                        min={0}
                        placeholder="Max"
                        aria-label="Highest price per day"
                        value={maxPrice}
                        onChange={(e) =>
                          updateParam((next) => {
                            if (e.target.value) next.set('maxPrice', e.target.value)
                            else next.delete('maxPrice')
                          })
                        }
                      />
                    </div>
                  </fieldset>

                  {FEATURE_GROUPS.map(({ group, label }) => {
                    const items = features.filter((f) => f.featureGroup === group)
                    if (items.length === 0) return null
                    const isExclusive = items[0]?.uniquePerCar ?? false
                    const selectedInGroup = items.find((f) => selectedFeatureIds.includes(f.id))?.id ?? null

                    return (
                      <fieldset key={group}>
                        <legend>{label}</legend>
                        {isExclusive ? (
                          <>
                            <label className="check">
                              <input
                                type="radio"
                                name={`catalog-${group}`}
                                checked={selectedInGroup === null}
                                onChange={() => setExclusiveFeature(group, null)}
                              />{' '}
                              Any
                            </label>
                            {items.map((item) => (
                              <label key={item.id} className="check">
                                <input
                                  type="radio"
                                  name={`catalog-${group}`}
                                  checked={selectedInGroup === item.id}
                                  onChange={() => setExclusiveFeature(group, item.id)}
                                />{' '}
                                {item.name}
                              </label>
                            ))}
                          </>
                        ) : (
                          items.map((item) => (
                            <label key={item.id} className="check">
                              <input
                                type="checkbox"
                                checked={selectedFeatureIds.includes(item.id)}
                                onChange={() => toggleMultiFeature(item.id)}
                              />{' '}
                              {item.name}
                            </label>
                          ))
                        )}
                      </fieldset>
                    )
                  })}

                  <fieldset>
                    <legend>Availability</legend>
                    <label className="check">
                      <input
                        type="checkbox"
                        checked={onlyAvailable}
                        onChange={(e) =>
                          updateParam((next) => {
                            if (e.target.checked) next.set('onlyAvailable', 'true')
                            else next.delete('onlyAvailable')
                          })
                        }
                      />{' '}
                      Only models with a car free for my dates
                    </label>
                  </fieldset>

                  <button className="btn btn--block" type="button" onClick={clearAllFilters}>
                    Clear all filters
                  </button>
                </form>
              </div>
            </details>

            <section aria-label="Results">
              <div className="catalog__tools">
                <input
                  className="input"
                  type="search"
                  placeholder="Search by model, for example Duster or Logan"
                  aria-label="Search by model"
                  value={searchInput}
                  onChange={(e) => setSearchInput(e.target.value)}
                />
                <select
                  className="select"
                  aria-label="Sort by"
                  value={sort}
                  onChange={(e) =>
                    updateParam((next) => {
                      next.set('sort', e.target.value)
                    })
                  }
                >
                  <option value="priceAsc">Price: low to high</option>
                  <option value="priceDesc">Price: high to low</option>
                  <option value="newest">Newest added</option>
                  <option value="nameAsc">Name A to Z</option>
                </select>
              </div>

              {selectedFeatureObjects.length > 0 && (
                <div className="applied">
                  <span className="muted">Active features:</span>
                  {selectedFeatureObjects.map((feat) => (
                    <button
                      key={feat.id}
                      type="button"
                      className="pill"
                      onClick={() => toggleMultiFeature(feat.id)}
                    >
                      {feat.name}
                    </button>
                  ))}
                </div>
              )}

              {loadState.status === 'loading' && <Spinner label="Loading car models" />}
              {loadState.status === 'error' && <Alert>{loadState.message}</Alert>}

              {loadState.status === 'ready' && loadState.data.items.length === 0 && (
                <div className="slip slip--pad">
                  <h2>No matching cars found</h2>
                  <p className="muted" style={{ marginTop: 8 }}>
                    {search
                      ? `No car models matched “${search}” with the current filters.`
                      : 'No car models match the selected filters.'}
                  </p>
                  {hasFilters && (
                    <button className="btn btn--primary" type="button" onClick={clearAllFilters}>
                      Reset search &amp; filters
                    </button>
                  )}
                </div>
              )}

              {loadState.status === 'ready' && loadState.data.items.length > 0 && (
                <>
                  <div className="grid">
                    {loadState.data.items.map((model) => (
                      <ModelCard key={model.id} model={model} startDate={startDate} endDate={endDate} />
                    ))}
                  </div>

                  {loadState.data.totalPages > 1 && (
                    <nav className="pager" aria-label="Pages">
                      <span className="muted">
                        Page {loadState.data.page} of {loadState.data.totalPages}
                      </span>
                      <ol>
                        <li>
                          <button type="button" disabled={page <= 1} onClick={() => goToPage(page - 1)}>
                            ← Previous
                          </button>
                        </li>
                        <li>
                          <span className="here" aria-current="page">
                            {loadState.data.page}
                          </span>
                        </li>
                        <li>
                          <button
                            type="button"
                            disabled={page >= loadState.data.totalPages}
                            onClick={() => goToPage(page + 1)}
                          >
                            Next →
                          </button>
                        </li>
                      </ol>
                    </nav>
                  )}
                </>
              )}
            </section>
          </div>
        </div>
      </div>
    </>
  )
}
