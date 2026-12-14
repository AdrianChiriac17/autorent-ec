import { useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyDots } from '../../../components/KeyDots'
import {
  computeRentalDays,
  formatDateRangeCompact,
  formatDays,
  formatShortDateTime,
  MOCK_MODELS,
  type CarTypeCategory,
} from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

const TYPES: readonly { label: CarTypeCategory; count: number }[] = [
  { label: 'City car', count: 9 },
  { label: 'Family saloon', count: 8 },
  { label: 'SUV', count: 8 },
  { label: 'Estate', count: 7 },
]

const BRANDS: readonly { label: string; count: number }[] = [
  { label: 'Dacia', count: 11 },
  { label: 'Renault', count: 8 },
  { label: 'Skoda', count: 7 },
  { label: 'Volkswagen', count: 6 },
]

const GEARBOXES = ['Any', 'Manual', 'Automatic'] as const
const ENGINES = ['Any', '1.0 TCe 90 HP', '1.5 dCi 115 HP', '1.5 TSI 150 HP', '2.0 TDI 150 HP'] as const
const COMFORT_FEATURES = ['Heated seats', 'Navigation', 'Panoramic roof'] as const
const ASSIST_FEATURES = ['Parking sensors', 'Rear camera', 'Adaptive cruise control'] as const
const SORT_OPTIONS = ['Price: low to high', 'Price: high to low', 'Best rated', 'Name A to Z'] as const

function toggleValue(list: string[], value: string): string[] {
  return list.includes(value) ? list.filter((item) => item !== value) : [...list, value]
}

export function CatalogPage() {
  const { dates, setDates } = useMockStore()
  const [params, setParams] = useSearchParams()
  const [editingDates, setEditingDates] = useState(false)
  const [draftFrom, setDraftFrom] = useState(dates.from)
  const [draftTo, setDraftTo] = useState(dates.to)
  const [filtersOpen, setFiltersOpen] = useState(() =>
    typeof window !== 'undefined' && window.matchMedia ? !window.matchMedia('(max-width: 960px)').matches : true,
  )

  const selectedTypes = params.getAll('type')
  const selectedBrands = params.getAll('brand')
  const selectedGear = params.get('gear') ?? 'Any'
  const selectedEngine = params.get('engine') ?? 'Any'
  const selectedFeatures = params.getAll('feature')
  const onlyFree = params.get('free') === '1'
  const minPriceRaw = params.get('min') ?? '100'
  const maxPriceRaw = params.get('max') ?? '400'
  const search = params.get('q') ?? ''
  const sort = params.get('sort') ?? 'Price: low to high'

  const minPrice = Number(minPriceRaw) || 0
  const maxPrice = Number(maxPriceRaw) || Infinity
  const dayCount = Math.max(1, computeRentalDays(dates.from, dates.to))

  function updateParams(mutator: (next: URLSearchParams) => void) {
    const next = new URLSearchParams(params)
    mutator(next)
    setParams(next, { replace: true })
  }

  function setMulti(key: string, values: string[]) {
    updateParams((next) => {
      next.delete(key)
      for (const value of values) {
        next.append(key, value)
      }
    })
  }

  function clearAll() {
    setParams({}, { replace: true })
  }

  const filteredModels = useMemo(() => {
    const q = search.trim().toLowerCase()
    const matches = MOCK_MODELS.filter((model) => {
      if (selectedTypes.length > 0 && !selectedTypes.includes(model.type)) return false
      if (selectedBrands.length > 0 && !selectedBrands.includes(model.brand)) return false
      if (selectedGear !== 'Any' && !model.gears.includes(selectedGear as 'Manual' | 'Automatic')) return false
      if (selectedEngine !== 'Any' && !model.engines.includes(selectedEngine)) return false
      if (selectedFeatures.length > 0 && !selectedFeatures.every((f) => model.features.includes(f))) return false
      if (onlyFree && model.freeCount <= 0) return false
      if (model.basePricePerDay < minPrice || model.basePricePerDay > maxPrice) return false
      if (q && !model.name.toLowerCase().includes(q)) return false
      return true
    })

    return [...matches].sort((a, b) => {
      if (sort === 'Price: high to low') return b.basePricePerDay - a.basePricePerDay
      if (sort === 'Best rated') return b.rating - a.rating
      if (sort === 'Name A to Z') return a.name.localeCompare(b.name)
      return a.basePricePerDay - b.basePricePerDay
    })
  }, [selectedTypes, selectedBrands, selectedGear, selectedEngine, selectedFeatures, onlyFree, minPrice, maxPrice, search, sort])

  const activePills: { id: string; label: string; remove: () => void }[] = []
  for (const type of selectedTypes) {
    activePills.push({ id: `type-${type}`, label: type, remove: () => setMulti('type', selectedTypes.filter((v) => v !== type)) })
  }
  for (const brand of selectedBrands) {
    activePills.push({ id: `brand-${brand}`, label: brand, remove: () => setMulti('brand', selectedBrands.filter((v) => v !== brand)) })
  }
  if (selectedGear !== 'Any') {
    activePills.push({ id: `gear-${selectedGear}`, label: selectedGear, remove: () => updateParams((n) => n.delete('gear')) })
  }
  if (selectedEngine !== 'Any') {
    activePills.push({ id: `eng-${selectedEngine}`, label: selectedEngine, remove: () => updateParams((n) => n.delete('engine')) })
  }
  for (const feature of selectedFeatures) {
    activePills.push({
      id: `feat-${feature}`,
      label: feature,
      remove: () => setMulti('feature', selectedFeatures.filter((v) => v !== feature)),
    })
  }
  if (onlyFree) {
    activePills.push({ id: 'free', label: 'Free for my dates', remove: () => updateParams((n) => n.delete('free')) })
  }

  function applyDraftDates() {
    if (computeRentalDays(draftFrom, draftTo) > 0) {
      setDates({ from: draftFrom, to: draftTo })
      setEditingDates(false)
    }
  }

  return (
    <>
      <div className="dates">
        <div className="wrap dates__row">
          <div className="field-read">
            <small>Pick-up</small>
            <b>{formatShortDateTime(dates.from)}</b>
          </div>
          <div className="field-read">
            <small>Return</small>
            <b>{formatShortDateTime(dates.to)}</b>
          </div>
          <div className="field-read">
            <small>Length</small>
            <b>{formatDays(dayCount)}</b>
          </div>
          <button
            className="btn"
            type="button"
            onClick={() => {
              setDraftFrom(dates.from)
              setDraftTo(dates.to)
              setEditingDates((prev) => !prev)
            }}
          >
            {editingDates ? 'Close dates' : 'Change dates'}
          </button>
        </div>
        {editingDates && (
          <div className="wrap" style={{ paddingBottom: 14 }}>
            <div className="row">
              <label className="field" style={{ margin: 0 }}>
                <small>Pick-up</small>
                <input
                  className="input"
                  type="datetime-local"
                  value={draftFrom}
                  onChange={(e) => setDraftFrom(e.target.value)}
                />
              </label>
              <label className="field" style={{ margin: 0 }}>
                <small>Return</small>
                <input
                  className="input"
                  type="datetime-local"
                  value={draftTo}
                  onChange={(e) => setDraftTo(e.target.value)}
                />
              </label>
              <button
                type="button"
                className="btn btn--primary"
                disabled={computeRentalDays(draftFrom, draftTo) <= 0}
                onClick={applyDraftDates}
              >
                Apply dates
              </button>
            </div>
          </div>
        )}
      </div>

      <div className="page">
        <div className="wrap">
          <div className="catalog__head">
            <div>
              <h1>Cars for {formatDateRangeCompact(dates.from, dates.to)}</h1>
              <p className="muted" style={{ marginTop: 8 }}>
                {MOCK_MODELS.length} models shown (up to 24 per page). You choose the exact car, down to its number plate.
              </p>
            </div>
          </div>

          <div className="catalog">
            <details
              className="filters slip"
              open={filtersOpen}
              onToggle={(e) => setFiltersOpen((e.currentTarget as HTMLDetailsElement).open)}
            >
              <summary>{activePills.length > 0 ? `Filters (${activePills.length} applied)` : 'Filters'}</summary>
              <div>
                <form onSubmit={(e) => e.preventDefault()}>
                  <fieldset>
                    <legend>Type</legend>
                    {TYPES.map((t) => (
                      <label key={t.label} className="check">
                        <input
                          type="checkbox"
                          checked={selectedTypes.includes(t.label)}
                          onChange={() => setMulti('type', toggleValue(selectedTypes, t.label))}
                        />{' '}
                        {t.label} <span className="count">{t.count}</span>
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Brand</legend>
                    {BRANDS.map((b) => (
                      <label key={b.label} className="check">
                        <input
                          type="checkbox"
                          checked={selectedBrands.includes(b.label)}
                          onChange={() => setMulti('brand', toggleValue(selectedBrands, b.label))}
                        />{' '}
                        {b.label} <span className="count">{b.count}</span>
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Price per day, lei</legend>
                    <div className="range">
                      <input
                        className="input"
                        type="number"
                        value={minPriceRaw}
                        aria-label="Lowest price per day"
                        onChange={(e) => updateParams((n) => n.set('min', e.target.value))}
                      />
                      <span>to</span>
                      <input
                        className="input"
                        type="number"
                        value={maxPriceRaw}
                        aria-label="Highest price per day"
                        onChange={(e) => updateParams((n) => n.set('max', e.target.value))}
                      />
                    </div>
                  </fieldset>

                  <fieldset>
                    <legend>Gearbox</legend>
                    {GEARBOXES.map((gear) => (
                      <label key={gear} className="check">
                        <input
                          type="radio"
                          name="gear"
                          checked={selectedGear === gear}
                          onChange={() =>
                            updateParams((n) => {
                              if (gear === 'Any') n.delete('gear')
                              else n.set('gear', gear)
                            })
                          }
                        />{' '}
                        {gear}
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Engine</legend>
                    {ENGINES.map((engine) => (
                      <label key={engine} className="check">
                        <input
                          type="radio"
                          name="engine"
                          checked={selectedEngine === engine}
                          onChange={() =>
                            updateParams((n) => {
                              if (engine === 'Any') n.delete('engine')
                              else n.set('engine', engine)
                            })
                          }
                        />{' '}
                        {engine}
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Comfort</legend>
                    {COMFORT_FEATURES.map((feat) => (
                      <label key={feat} className="check">
                        <input
                          type="checkbox"
                          checked={selectedFeatures.includes(feat)}
                          onChange={() => setMulti('feature', toggleValue(selectedFeatures, feat))}
                        />{' '}
                        {feat}
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Driver assistance</legend>
                    {ASSIST_FEATURES.map((feat) => (
                      <label key={feat} className="check">
                        <input
                          type="checkbox"
                          checked={selectedFeatures.includes(feat)}
                          onChange={() => setMulti('feature', toggleValue(selectedFeatures, feat))}
                        />{' '}
                        {feat}
                      </label>
                    ))}
                  </fieldset>

                  <fieldset>
                    <legend>Availability</legend>
                    <label className="check">
                      <input
                        type="checkbox"
                        checked={onlyFree}
                        onChange={(e) =>
                          updateParams((n) => {
                            if (e.target.checked) n.set('free', '1')
                            else n.delete('free')
                          })
                        }
                      />{' '}
                      Only models with a car free for my dates
                    </label>
                  </fieldset>

                  <button className="btn btn--block" type="button" onClick={clearAll}>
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
                  placeholder="Search by model, for example Duster"
                  aria-label="Search by model"
                  value={search}
                  onChange={(e) =>
                    updateParams((n) => {
                      const val = e.target.value
                      if (val) n.set('q', val)
                      else n.delete('q')
                    })
                  }
                />
                <select
                  className="select"
                  aria-label="Sort by"
                  value={sort}
                  onChange={(e) =>
                    updateParams((n) => {
                      n.set('sort', e.target.value)
                    })
                  }
                >
                  {SORT_OPTIONS.map((option) => (
                    <option key={option} value={option}>
                      {option}
                    </option>
                  ))}
                </select>
              </div>

              <div className="applied">
                <span className="muted">
                  {filteredModels.length} of {MOCK_MODELS.length} models on this page
                  {activePills.length > 0 || search.trim() ? ' match' : ''}
                </span>
                {activePills.map((pill) => (
                  <button key={pill.id} type="button" className="pill" onClick={pill.remove}>
                    {pill.label}
                  </button>
                ))}
              </div>

              {filteredModels.length === 0 ? (
                <div className="slip slip--pad">
                  <h3>No model matches these filters</h3>
                  <p className="muted" style={{ margin: '6px 0 14px' }}>
                    Try fewer features or a wider price range.
                  </p>
                  <button type="button" className="btn" onClick={clearAll}>
                    Clear all filters
                  </button>
                </div>
              ) : (
                <div className="grid">
                  {filteredModels.map((model) => {
                    const isOut = model.freeCount <= 0
                    return (
                      <Link key={model.slug} className={`model ${isOut ? 'is-out' : ''}`.trim()} to={`/models/${model.slug}`}>
                        <div className="model__img" style={model.image ? undefined : { color: model.silhouetteColor }}>
                          {model.image ? (
                            <img src={model.image} alt={model.name} />
                          ) : (
                            <CarSilhouette shape={model.silhouette} />
                          )}
                        </div>
                        <div className="model__body">
                          <h3>{model.name}</h3>
                          <span className="muted">
                            {model.year}, {model.seats} seats, {model.type.toLowerCase()}
                          </span>
                          <span className="muted">
                            <span className="stars" aria-hidden="true">
                              ★
                            </span>{' '}
                            {model.rating.toFixed(1)} from {model.reviewCount} reviews
                          </span>
                          <p className="model__price">
                            from <b>{model.basePricePerDay}</b> lei a day
                          </p>
                          <p className="model__free">
                            <KeyDots filled={model.freeCount} total={model.totalCount} />{' '}
                            {isOut
                              ? `None free until ${model.unavailableUntil ?? 'later'}`
                              : `${model.freeCount} of ${model.totalCount} cars free`}
                          </p>
                        </div>
                      </Link>
                    )
                  })}
                </div>
              )}

              <nav className="pager" aria-label="Pages">
                <span className="muted">Page 1 of 1</span>
                <ol>
                  <li>
                    <span className="here" aria-current="page">
                      1
                    </span>
                  </li>
                </ol>
              </nav>
            </section>
          </div>
        </div>
      </div>
    </>
  )
}
