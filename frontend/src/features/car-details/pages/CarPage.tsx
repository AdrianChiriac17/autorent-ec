import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import {
  computeRentalDays,
  EXTRA_OPTIONS,
  extraCost,
  findFleetCarByParam,
  findModelBySlug,
  formatDays,
  formatLei,
  getCarsForModel,
  plateToParam,
  type ExtraOptionName,
} from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

const DEC_2026_DAYS = [7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20] as const

export function CarPage() {
  const { plate: plateParam } = useParams()
  const navigate = useNavigate()
  const { dates, addToCart, isSaved, toggleSavedCar } = useMockStore()

  const car = findFleetCarByParam(plateParam)
  const model = findModelBySlug(car.modelSlug)
  const siblingCars = getCarsForModel(model)
  const gallery = model.gallery ?? []

  const [selectedPhotoIdx, setSelectedPhotoIdx] = useState(0)
  const [from, setFrom] = useState(dates.from)
  const [to, setTo] = useState(dates.to)
  const [selectedExtras, setSelectedExtras] = useState<ExtraOptionName[]>(['Child seat', 'Additional driver'])
  const [cartNotice, setCartNotice] = useState<string | null>(null)

  const dayCount = computeRentalDays(from, to)
  const validDates = dayCount > 0

  const clash = !validDates
    ? false
    : car.busyRangesDec2026.some(([startDay, endDay]) => {
        const a = new Date(from).getTime()
        const b = new Date(to).getTime()
        const busyStart = new Date(2026, 11, startDay, 10).getTime()
        const busyEnd = new Date(2026, 11, endDay, 10).getTime()
        return a < busyEnd && b > busyStart
      })

  const totalCost = !validDates
    ? 0
    : dayCount * car.dailyRate + selectedExtras.reduce((sum, name) => sum + extraCost(name, dayCount), 0)

  // Compute grid columns for the 14-day December 2026 calendar strip (days 7..20)
  const stripInterval = useMemo(() => {
    if (!validDates) return { visible: false, start: 0, end: 0 }
    const first = new Date(2026, 11, 7).getTime()
    const a = new Date(from).getTime()
    const b = new Date(to).getTime()
    const start = Math.max(1, Math.floor((a - first) / 86_400_000) + 1)
    const end = Math.min(15, Math.floor((b - 1 - first) / 86_400_000) + 2)
    const visible = start < end && start <= 14 && end >= 2
    return { visible, start, end }
  }, [validDates, from, to])

  const canAdd = validDates && !clash
  const saved = isSaved(car.plate)
  const activePhoto = gallery[selectedPhotoIdx] ?? gallery[0]

  function toggleExtra(name: ExtraOptionName) {
    setSelectedExtras((prev) => (prev.includes(name) ? prev.filter((item) => item !== name) : [...prev, name]))
  }

  function handleAddToCart() {
    if (!canAdd) return
    const res = addToCart({
      plate: car.plate,
      modelSlug: model.slug,
      modelName: model.name,
      year: model.year,
      dailyRate: car.dailyRate,
      from,
      to,
      featuresSummary: car.features.join(', ').toLowerCase(),
      image: model.image,
      silhouette: model.silhouette,
      silhouetteColor: model.silhouetteColor,
      extras: selectedExtras,
    })
    if (!res.ok && res.reason) {
      setCartNotice(res.reason)
      return
    }
    navigate('/cart')
  }

  function handleToggleSave() {
    toggleSavedCar({
      plate: car.plate,
      modelSlug: model.slug,
      modelName: model.name,
      featuresSummary: car.features.join(', '),
      dailyRate: car.dailyRate,
      image: model.image,
      silhouette: model.silhouette,
      silhouetteColor: '#b9862b',
      isFree: !clash,
      statusText: clash ? car.unavailableReason ?? 'Unavailable for your dates' : 'Free for your dates',
    })
  }

  return (
    <div className="page" style={{ paddingBottom: 0 }}>
      <div className="wrap">
        <p className="crumbs">
          <Link to="/catalog">Cars</Link> / <Link to={`/models/${model.slug}`}>{model.name}</Link> / {car.plate}
        </p>

        <div className="carhead">
          <h1>
            {model.name} {model.year}
          </h1>
          <KeyTag label={car.plate} size="lg" holeColor="var(--counter)" />
        </div>
        <p className="muted">
          {model.type}, {model.seats} seats.{' '}
          <span className="stars" aria-hidden="true">
            ★
          </span>{' '}
          {model.rating.toFixed(1)} from {model.reviewCount} reviews of this model.
        </p>

        <div className="car">
          <div>
            <div className="slip photo" style={activePhoto ? undefined : { color: model.silhouetteColor }}>
              {activePhoto ? (
                <img src={activePhoto.src} alt={activePhoto.alt} />
              ) : (
                <CarSilhouette shape={model.silhouette} />
              )}
            </div>
            {gallery.length > 1 && (
              <div className="thumbs">
                {gallery.map((photo, idx) => (
                  <button
                    key={photo.src}
                    type="button"
                    aria-pressed={idx === selectedPhotoIdx}
                    onClick={() => setSelectedPhotoIdx(idx)}
                  >
                    <img src={photo.src} alt={photo.alt} />
                  </button>
                ))}
              </div>
            )}

            <section className="block-gap">
              <h2>What this car has</h2>
              <div className="slip slip--pad">
                <table className="fitted">
                  <tbody>
                    <tr>
                      <th>Model</th>
                      <td>{model.name}, base price</td>
                      <td className="num">{model.basePricePerDay} lei a day</td>
                    </tr>
                    {car.featureBreakdown.map((item, idx) => (
                      <tr key={`${item.label}-${idx}`}>
                        <th>{item.group}</th>
                        <td>{item.label}</td>
                        <td className="num">{item.extraPerDay > 0 ? `+ ${item.extraPerDay}` : 'included'}</td>
                      </tr>
                    ))}
                    <tr>
                      <th>
                        <b style={{ color: 'var(--ink)' }}>This car</b>
                      </th>
                      <td />
                      <td className="num">
                        <b style={{ color: 'var(--ink)', fontSize: '1.25rem' }}>{car.dailyRate} lei a day</b>
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>
              <p className="fine">
                These are fitted to this car and included in its daily rate. Other {model.name.split(' ').at(-1)}s have
                a different set; compare them below.
              </p>
            </section>

            <section className="block-gap">
              <h2>When {car.plate} is free</h2>
              <div className="slip slip--pad">
                <div className="cal" role="img" aria-label={`7 to 20 December availability strip for ${car.plate}`}>
                  <div className="cal__days" aria-hidden="true">
                    {DEC_2026_DAYS.map((day, idx) => {
                      const col = idx + 1
                      const inRange = stripInterval.visible && col >= stripInterval.start && col < stripInterval.end
                      return (
                        <span key={day} className={inRange ? 'req' : undefined}>
                          {day}
                        </span>
                      )
                    })}
                  </div>
                  <div className="cal__track">
                    {stripInterval.visible && (
                      <span
                        className="cal__req"
                        style={{ gridColumn: `${stripInterval.start} / ${stripInterval.end}` }}
                      />
                    )}
                    {car.busyRangesDec2026.map(([startDay, endDay]) => {
                      const startCol = Math.max(1, startDay - 6)
                      const endCol = Math.min(15, endDay - 6)
                      return (
                        <span
                          key={`${startDay}-${endDay}`}
                          className="cal__busy"
                          style={{ gridColumn: `${startCol} / ${endCol}` }}
                        >
                          Rented
                        </span>
                      )
                    })}
                  </div>
                </div>
                <p style={{ margin: '14px 0 0' }}>
                  <span className={`stamp ${canAdd ? 'stamp--ok' : 'stamp--no'}`}>
                    {!validDates ? 'Check your dates' : clash ? 'Already rented on these dates' : 'Free for your dates'}
                  </span>
                </p>
                <p className="fine">Days shown are in December 2026.</p>
              </div>
            </section>
          </div>

          <aside className="book slip" aria-label="Rent this car">
            <div className="book__in">
              <h2>Rent {car.plate}</h2>
              {cartNotice && (
                <p className="notice notice--bad" role="alert">
                  {cartNotice}
                </p>
              )}
              <div className="book__dates">
                <div>
                  <label htmlFor="from">Pick-up</label>
                  <input
                    className="input"
                    id="from"
                    type="datetime-local"
                    value={from}
                    onChange={(e) => setFrom(e.target.value)}
                  />
                </div>
                <div>
                  <label htmlFor="to">Return</label>
                  <input
                    className="input"
                    id="to"
                    type="datetime-local"
                    value={to}
                    onChange={(e) => setTo(e.target.value)}
                  />
                </div>
              </div>
              <p className="fine" style={{ marginTop: 6, color: validDates ? undefined : 'var(--stamp-red)' }}>
                {validDates
                  ? `${formatDays(dayCount)}. A started day counts as a full day.`
                  : 'The return must be after the pick-up.'}
              </p>

              <hr />
              <h3 style={{ marginBottom: 6 }}>Add extras</h3>
              {EXTRA_OPTIONS.map((opt) => (
                <label key={opt.name} className="check">
                  <input
                    type="checkbox"
                    checked={selectedExtras.includes(opt.name)}
                    onChange={() => toggleExtra(opt.name)}
                  />{' '}
                  {opt.name}{' '}
                  <span className="price">
                    {opt.price} lei {opt.per === 'day' ? 'a day' : 'once'}
                  </span>
                </label>
              ))}

              <hr />
              <dl className="lines">
                {validDates && (
                  <>
                    <div>
                      <dt>
                        Car, {formatDays(dayCount)} × {car.dailyRate} lei
                      </dt>
                      <dd>{formatLei(dayCount * car.dailyRate)}</dd>
                    </div>
                    {EXTRA_OPTIONS.filter((opt) => selectedExtras.includes(opt.name)).map((opt) => (
                      <div key={opt.name}>
                        <dt>{opt.per === 'day' ? `${opt.name}, ${formatDays(dayCount)} × ${opt.price} lei` : opt.name}</dt>
                        <dd>{formatLei(extraCost(opt.name, dayCount))}</dd>
                      </div>
                    ))}
                  </>
                )}
                <div className="total">
                  <dt>Total for this car</dt>
                  <dd>{validDates ? formatLei(totalCost) : '–'}</dd>
                </div>
              </dl>

              <p style={{ marginTop: 16 }}>
                <button
                  type="button"
                  className="btn btn--primary btn--block"
                  disabled={!canAdd}
                  onClick={handleAddToCart}
                >
                  {canAdd ? 'Add to cart' : 'Pick other dates to add this car'}
                </button>
              </p>
              <p style={{ margin: 0 }}>
                <button className="btn btn--block" type="button" onClick={handleToggleSave}>
                  {saved ? 'Remove from saved cars' : 'Save this car for later'}
                </button>
              </p>
              <p className="fine">
                Pick-up place and its fee are chosen at checkout. The car is held for you once you start paying.
              </p>
            </div>
          </aside>
        </div>
      </div>

      <section className="board" aria-labelledby="board-title">
        <div className="wrap">
          <h2 id="board-title">
            All {siblingCars.length} {model.name.split(' ').at(-1)}
            {siblingCars.length === 1 ? '' : 's'} on the board
          </h2>
          <p>Each key is one car. Prices differ because each car is fitted differently. A missing key is out for your dates.</p>
          <div className="board__hooks">
            {siblingCars.map((sibling) => {
              const isCurrent = sibling.plate === car.plate
              if (isCurrent) {
                return (
                  <div key={sibling.plate} className="hook is-here">
                    <KeyTag label={sibling.plate} />
                    <small>
                      {sibling.engine}, {sibling.transmission.toLowerCase()}
                      <br />
                      {sibling.features.slice(2).join(', ') || 'Standard trim'}
                    </small>
                    <b className="num">{sibling.dailyRate} lei a day</b>
                    <em>You are looking at this one</em>
                  </div>
                )
              }
              return (
                <Link
                  key={sibling.plate}
                  className={`hook ${sibling.freeForDefaultDates ? '' : 'is-out'}`.trim()}
                  to={`/cars/${plateToParam(sibling.plate)}`}
                >
                  <KeyTag label={sibling.plate} out={!sibling.freeForDefaultDates} />
                  <small>
                    {sibling.engine}, {sibling.transmission.toLowerCase()}
                    <br />
                    {sibling.features.slice(2).join(', ') || 'Standard trim'}
                  </small>
                  <b className="num">{sibling.dailyRate} lei a day</b>
                  <em>{sibling.freeForDefaultDates ? 'Free for your dates' : sibling.unavailableReason ?? 'Unavailable'}</em>
                </Link>
              )
            })}
          </div>
        </div>
      </section>

      <div className="wrap" style={{ paddingBottom: 72 }}>
        <section className="block-gap" style={{ maxWidth: 720 }}>
          <h2>What renters say about the {model.name.split(' ').at(-1)}</h2>
          <div className="slip slip--pad">
            {model.reviews.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                No reviews yet for this model.
              </p>
            ) : (
              <>
                {model.reviews.map((rev) => (
                  <div key={rev.id} className="review">
                    <p style={{ marginBottom: 4 }}>
                      <span className="stars" aria-label={`${rev.stars} out of 5`}>
                        {'★'.repeat(rev.stars)}
                        {'☆'.repeat(5 - rev.stars)}
                      </span>{' '}
                      <b>{rev.author}</b> <span className="muted">{rev.context}</span>
                    </p>
                    <p style={{ margin: 0 }}>{rev.comment}</p>
                  </div>
                ))}
                <p style={{ margin: '12px 0 0' }}>
                  <Link to={`/models/${model.slug}`}>Read all {model.reviewCount} reviews</Link>
                </p>
              </>
            )}
          </div>
        </section>
      </div>
    </div>
  )
}
