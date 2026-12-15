import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { useCart } from '../../cart/hooks/useCart'
import { catalogApi } from '../../catalog/api/catalogApi'
import type { CarDetail, CarSummary, ExtraOption } from '../../catalog/types'
import {
  calculateRentalDays,
  carryDateQuery,
  defaultRentalWindow,
  localInputToIsoUtc,
} from '../../catalog/utils/dates'
import { wishlistApi } from '../../wishlist/api/wishlistApi'

type CarLoadState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; car: CarDetail; extras: ExtraOption[]; siblings: CarSummary[] }

export function CarPage() {
  const { id } = useParams<{ id: string }>()
  const rawParam = (id ?? '').trim()
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const location = useLocation()
  const { state: auth } = useAuth()
  const { addItem } = useCart()

  const fallbackWindow = useState(defaultRentalWindow)[0]
  const startDate = params.get('startDate') ?? fallbackWindow.startLocal
  const endDate = params.get('endDate') ?? fallbackWindow.endLocal

  const [loaded, setLoaded] = useState<{ key: string; state: Exclude<CarLoadState, { status: 'loading' }> } | null>(null)
  const [selectedExtraIds, setSelectedExtraIds] = useState<number[]>([])
  const [imageSelection, setImageSelection] = useState<{ carKey: string; index: number }>({ carKey: '', index: 0 })
  const [adding, setAdding] = useState(false)
  const [addError, setAddError] = useState<string | null>(null)
  const [savedCarIds, setSavedCarIds] = useState<Set<number>>(() => new Set())
  const [savingWishlist, setSavingWishlist] = useState(false)
  const [wishlistError, setWishlistError] = useState<string | null>(null)

  const isNumericId = /^\d+$/.test(rawParam) && Number(rawParam) > 0
  const validParam = isNumericId || rawParam.length > 0
  const dateRangeValid = startDate < endDate
  const isoStart = dateRangeValid ? localInputToIsoUtc(startDate) : undefined
  const isoEnd = dateRangeValid ? localInputToIsoUtc(endDate) : undefined
  const requestKey = `${rawParam}|${isoStart ?? ''}|${isoEnd ?? ''}`

  useEffect(() => {
    if (!validParam) {
      return
    }

    const controller = new AbortController()
    const carPromise = isNumericId
      ? catalogApi.getCar(Number(rawParam), { startDate: isoStart, endDate: isoEnd }, controller.signal)
      : catalogApi.getCarByPlate(rawParam, { startDate: isoStart, endDate: isoEnd }, controller.signal)

    Promise.all([carPromise, catalogApi.listExtraOptions(controller.signal)])
      .then(async ([carData, extraList]) => {
        const siblingCars = await catalogApi.listCars(
          { carModelId: carData.carModelId, startDate: isoStart, endDate: isoEnd },
          controller.signal,
        )
        setLoaded({
          key: requestKey,
          state: { status: 'ready', car: carData, extras: extraList, siblings: siblingCars },
        })
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        const message = err instanceof ApiError ? err.message : 'Failed to load car details.'
        setLoaded({ key: requestKey, state: { status: 'error', message } })
      })

    return () => controller.abort()
  }, [rawParam, isNumericId, validParam, isoStart, isoEnd, requestKey])

  useEffect(() => {
    if (auth.status !== 'authenticated') {
      return
    }

    const controller = new AbortController()
    wishlistApi
      .list(undefined, controller.signal)
      .then((items) => {
        setSavedCarIds(new Set(items.map((item) => item.carId)))
      })
      .catch(() => {
        // Non-critical initial wishlist lookup; toggle actions surface errors directly.
      })

    return () => controller.abort()
  }, [auth.status])

  const loadState: CarLoadState = !validParam
    ? { status: 'error', message: 'Invalid car identifier.' }
    : loaded?.key === requestKey
      ? loaded.state
      : { status: 'loading' }

  function updateDate(key: 'startDate' | 'endDate', value: string) {
    const next = new URLSearchParams(params)
    next.set(key, value)
    if (key === 'startDate' && !params.get('endDate')) next.set('endDate', endDate)
    if (key === 'endDate' && !params.get('startDate')) next.set('startDate', startDate)
    setParams(next, { replace: true })
  }

  function toggleExtra(extraId: number) {
    setSelectedExtraIds((prev) => (prev.includes(extraId) ? prev.filter((x) => x !== extraId) : [...prev, extraId]))
  }

  async function handleAddToCart(car: CarDetail) {
    if (!isoStart || !isoEnd || !car.isAvailable) return
    setAddError(null)

    if (auth.status === 'anonymous') {
      navigate('/login', { state: { from: `${location.pathname}${location.search}` } })
      return
    }

    setAdding(true)
    try {
      await addItem({
        carId: car.id,
        startDate: isoStart,
        endDate: isoEnd,
        extraOptionIds: selectedExtraIds,
      })
      navigate('/cart')
    } catch (err: unknown) {
      setAddError(err instanceof ApiError ? err.message : 'Could not add this car to your cart.')
    } finally {
      setAdding(false)
    }
  }

  if (loadState.status === 'loading') {
    return (
      <div className="page">
        <Spinner label="Loading car details" />
      </div>
    )
  }

  if (loadState.status === 'error') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <Alert>{loadState.message}</Alert>
          <Link to="/catalog" className="btn">
            ← Back to catalog
          </Link>
        </div>
      </div>
    )
  }

  const { car, extras, siblings } = loadState
  const activeImageIdx = imageSelection.carKey === requestKey ? imageSelection.index : 0
  const activeImage = car.images[activeImageIdx] ?? car.images[0]
  const rentalDays = dateRangeValid ? calculateRentalDays(startDate, endDate) : 0
  const dateQuery = carryDateQuery(startDate, endDate)
  const chosenExtras = extras.filter((e) => selectedExtraIds.includes(e.id))
  const carSubtotal = rentalDays * car.dailyRate
  const extrasTotal = chosenExtras.reduce(
    (sum, item) => sum + (item.pricingType === 'PerDay' ? item.price * rentalDays : item.price),
    0,
  )
  const estimatedTotal = carSubtotal + extrasTotal
  const saved = auth.status === 'authenticated' && savedCarIds.has(car.id)

  async function handleToggleSaved(carId: number) {
    setWishlistError(null)
    if (auth.status !== 'authenticated') {
      navigate('/login', { state: { from: `${location.pathname}${location.search}` } })
      return
    }

    setSavingWishlist(true)
    try {
      if (savedCarIds.has(carId)) {
        await wishlistApi.remove(carId)
        setSavedCarIds((prev) => {
          const next = new Set(prev)
          next.delete(carId)
          return next
        })
      } else {
        await wishlistApi.add(carId)
        setSavedCarIds((prev) => new Set(prev).add(carId))
      }
    } catch (err: unknown) {
      setWishlistError(err instanceof ApiError ? err.message : 'Could not update saved cars.')
    } finally {
      setSavingWishlist(false)
    }
  }

  return (
    <div className="page" style={{ paddingBottom: 0 }}>
      <div className="wrap">
        <p className="crumbs">
          <Link to={`/catalog${dateQuery}`}>Cars</Link> /{' '}
          <Link to={`/models/${car.carModelId}${dateQuery}`}>
            {car.brandName} {car.modelName}
          </Link>{' '}
          / {car.licensePlate}
        </p>

        <div className="carhead">
          <h1>
            {car.brandName} {car.modelName} {car.modelYear}
          </h1>
          <KeyTag label={car.licensePlate} size="lg" holeColor="var(--counter)" />
        </div>
        <p className="muted">
          {car.seats} seats · VIN {car.vin}
        </p>

        <div className="car">
          <div>
            <div className="slip photo">
              {activeImage ? (
                <img src={activeImage.imageUrl} alt={`${car.brandName} ${car.modelName} (${car.licensePlate})`} />
              ) : (
                <span className="muted">No image</span>
              )}
            </div>
            {car.images.length > 1 && (
              <div className="thumbs">
                {car.images.map((img, index) => (
                  <button
                    key={img.id}
                    type="button"
                    aria-pressed={index === activeImageIdx}
                    onClick={() => setImageSelection({ carKey: requestKey, index })}
                  >
                    <img src={img.imageUrl} alt={`${car.modelName} view ${index + 1}`} />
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
                      <td>
                        {car.brandName} {car.modelName}, base price
                      </td>
                      <td className="num">{car.basePricePerDay} lei a day</td>
                    </tr>
                    {car.features.map((feat) => (
                      <tr key={feat.carFeatureId}>
                        <th>{feat.featureGroup}</th>
                        <td>{feat.name}</td>
                        <td className="num">{feat.extraPricePerDay === 0 ? 'included' : `+ ${feat.extraPricePerDay}`}</td>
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
                These are fitted to this car and included in its daily rate. Other {car.modelName} units have a different set.
              </p>
            </section>

            <section className="block-gap">
              <h2>Availability</h2>
              <div className="slip slip--pad">
                <span className={`stamp ${car.isAvailable ? 'stamp--ok' : 'stamp--no'}`}>
                  {car.isAvailable ? 'Free for your dates' : 'Unavailable for selected dates'}
                </span>
                <p className="fine">
                  Final reservation holds are verified atomically in PostgreSQL when you proceed to payment.
                </p>
              </div>
            </section>
          </div>

          <aside className="book slip" aria-label="Rent this car">
            <div className="book__in">
              <h2>Rent {car.licensePlate}</h2>
              <div className="book__dates">
                <div>
                  <label htmlFor="from">Pick-up</label>
                  <input
                    className="input"
                    id="from"
                    type="datetime-local"
                    value={startDate}
                    onChange={(e) => updateDate('startDate', e.target.value)}
                  />
                </div>
                <div>
                  <label htmlFor="to">Return</label>
                  <input
                    className="input"
                    id="to"
                    type="datetime-local"
                    value={endDate}
                    onChange={(e) => updateDate('endDate', e.target.value)}
                  />
                </div>
              </div>
              {!dateRangeValid ? (
                <div style={{ marginTop: 10 }}>
                  <Alert>Return date must be after pick-up date.</Alert>
                </div>
              ) : (
                <p className="fine" style={{ marginTop: 6 }}>
                  {rentalDays} {rentalDays === 1 ? 'day' : 'days'}. A started day counts as a full day.
                </p>
              )}

              {extras.length > 0 && (
                <>
                  <hr />
                  <h3 style={{ marginBottom: 6 }}>Add extras</h3>
                  {extras.map((extra) => (
                    <label key={extra.id} className="check">
                      <input
                        type="checkbox"
                        checked={selectedExtraIds.includes(extra.id)}
                        onChange={() => toggleExtra(extra.id)}
                      />{' '}
                      {extra.name}{' '}
                      <span className="price">
                        {extra.price} lei {extra.pricingType === 'PerDay' ? 'a day' : 'once'}
                      </span>
                    </label>
                  ))}
                </>
              )}

              <hr />
              <dl className="lines">
                {dateRangeValid && (
                  <>
                    <div>
                      <dt>
                        Car, {rentalDays} {rentalDays === 1 ? 'day' : 'days'} × {car.dailyRate} lei
                      </dt>
                      <dd>{carSubtotal} lei</dd>
                    </div>
                    {chosenExtras.map((extra) => {
                      const cost = extra.pricingType === 'PerDay' ? extra.price * rentalDays : extra.price
                      return (
                        <div key={extra.id}>
                          <dt>{extra.name}</dt>
                          <dd>{cost} lei</dd>
                        </div>
                      )
                    })}
                  </>
                )}
                <div className="total">
                  <dt>Total for this car</dt>
                  <dd>{dateRangeValid ? `${estimatedTotal} lei` : '–'}</dd>
                </div>
              </dl>

              {addError && (
                <div style={{ marginTop: 12 }}>
                  <Alert>{addError}</Alert>
                </div>
              )}

              <p style={{ marginTop: 16 }}>
                <button
                  type="button"
                  className="btn btn--primary btn--block"
                  disabled={!car.isAvailable || !dateRangeValid || adding}
                  onClick={() => void handleAddToCart(car)}
                >
                  {adding
                    ? 'Adding to cart…'
                    : car.isAvailable
                      ? 'Add to cart'
                      : 'Unavailable for selected dates'}
                </button>
              </p>
              {wishlistError && (
                <div style={{ marginTop: 10 }}>
                  <Alert>{wishlistError}</Alert>
                </div>
              )}
              <p style={{ margin: 0 }}>
                <button
                  className="btn btn--block"
                  type="button"
                  disabled={savingWishlist}
                  onClick={() => void handleToggleSaved(car.id)}
                >
                  {savingWishlist
                    ? 'Saving…'
                    : saved
                      ? 'Remove from saved cars'
                      : 'Save this car for later'}
                </button>
              </p>
              <p className="fine">
                Pick-up place and its fee are chosen at checkout. Final totals are recalculated on the server.
              </p>
            </div>
          </aside>
        </div>
      </div>

      {siblings.length > 1 && (
        <section className="board" aria-labelledby="board-title">
          <div className="wrap">
            <h2 id="board-title">
              All {siblings.length} {car.modelName} {siblings.length === 1 ? 'car' : 'cars'} on the board
            </h2>
            <p>Each key is one car. Prices differ because each car is fitted differently.</p>
            <div className="board__hooks">
              {siblings.map((sibling) => {
                const isCurrent = sibling.id === car.id
                if (isCurrent) {
                  return (
                    <div key={sibling.id} className="hook is-here">
                      <KeyTag label={sibling.licensePlate} />
                      <small>{sibling.features.map((f) => f.name).join(', ')}</small>
                      <b className="num">{sibling.dailyRate} lei a day</b>
                      <em>You are looking at this one</em>
                    </div>
                  )
                }
                return (
                  <Link
                    key={sibling.id}
                    className={`hook ${sibling.isAvailable ? '' : 'is-out'}`.trim()}
                    to={`/cars/${sibling.id}${dateQuery}`}
                  >
                    <KeyTag label={sibling.licensePlate} out={!sibling.isAvailable} />
                    <small>{sibling.features.map((f) => f.name).join(', ')}</small>
                    <b className="num">{sibling.dailyRate} lei a day</b>
                    <em>{sibling.isAvailable ? 'Free for your dates' : 'Unavailable for dates'}</em>
                  </Link>
                )
              })}
            </div>
          </div>
        </section>
      )}
    </div>
  )
}
