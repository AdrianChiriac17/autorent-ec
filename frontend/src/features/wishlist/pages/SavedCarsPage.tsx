import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { useCart } from '../../cart/hooks/useCart'
import { formatLei } from '../../cart/utils/format'
import {
  calculateRentalDays,
  carryDateQuery,
  defaultRentalWindow,
  localInputToIsoUtc,
} from '../../catalog/utils/dates'
import { wishlistApi } from '../api/wishlistApi'
import type { WishlistItem } from '../types'

export function SavedCarsPage() {
  const { state: auth } = useAuth()
  const { addItem } = useCart()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()

  const [fallbackWindow] = useState(defaultRentalWindow)
  const startDate = params.get('startDate') ?? fallbackWindow.startLocal
  const endDate = params.get('endDate') ?? fallbackWindow.endLocal
  const dateRangeValid = startDate < endDate
  const isoStart = dateRangeValid ? localInputToIsoUtc(startDate) : undefined
  const isoEnd = dateRangeValid ? localInputToIsoUtc(endDate) : undefined

  const [items, setItems] = useState<WishlistItem[]>([])
  const [loadedKey, setLoadedKey] = useState<string | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [busyCarId, setBusyCarId] = useState<number | null>(null)

  const requestKey = `${auth.status}|${isoStart ?? ''}|${isoEnd ?? ''}`

  useEffect(() => {
    if (auth.status !== 'authenticated') {
      return
    }

    const controller = new AbortController()
    wishlistApi
      .list({ startDate: isoStart, endDate: isoEnd }, controller.signal)
      .then((rows) => {
        setItems(rows)
        setLoadError(null)
        setLoadedKey(requestKey)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setLoadError(err instanceof ApiError ? err.message : 'Could not load saved cars.')
        setLoadedKey(requestKey)
      })

    return () => controller.abort()
  }, [auth.status, isoStart, isoEnd, requestKey])

  function updateDate(key: 'startDate' | 'endDate', value: string) {
    const next = new URLSearchParams(params)
    next.set(key, value)
    if (key === 'startDate' && !params.get('endDate')) next.set('endDate', endDate)
    if (key === 'endDate' && !params.get('startDate')) next.set('startDate', startDate)
    setParams(next, { replace: true })
  }

  async function handleRemove(carId: number) {
    setBusyCarId(carId)
    setActionError(null)
    try {
      await wishlistApi.remove(carId)
      setItems((prev) => prev.filter((item) => item.carId !== carId))
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not remove saved car.')
    } finally {
      setBusyCarId(null)
    }
  }

  async function handleMoveToCart(item: WishlistItem) {
    if (!isoStart || !isoEnd || !item.isAvailable) return
    setBusyCarId(item.carId)
    setActionError(null)
    try {
      await addItem({
        carId: item.carId,
        startDate: isoStart,
        endDate: isoEnd,
        extraOptionIds: [],
      })
      try {
        await wishlistApi.remove(item.carId)
      } catch {
        // Cart item was created; do not block navigation if wishlist cleanup fails transiently.
      }
      navigate('/cart')
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not move this car to your cart.')
    } finally {
      setBusyCarId(null)
    }
  }

  if (auth.status === 'loading') {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Checking your account…" />
        </div>
      </div>
    )
  }

  if (auth.status === 'anonymous') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <div className="slip slip--pad">
            <h1>Saved cars</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Log in to view your saved cars and check their availability for your dates.
            </p>
            <div className="row" style={{ marginTop: 16 }}>
              <Link className="btn btn--primary" to="/login" state={{ from: '/saved' }}>
                Log in
              </Link>
              <Link className="btn" to="/catalog">
                Browse cars
              </Link>
            </div>
          </div>
        </div>
      </div>
    )
  }

  const loading = loadedKey !== requestKey
  const dayCount = dateRangeValid ? calculateRentalDays(startDate, endDate) : 0
  const dateQuery = carryDateQuery(startDate, endDate)

  return (
    <div className="page">
      <div className="wrap">
        <h1>Saved cars</h1>
        <p className="muted" style={{ marginTop: 8 }}>
          <span>{items.length === 1 ? '1 car saved.' : `${items.length} cars saved.`}</span> You save a specific
          car, so the plate and equipment stay the same. Saving does not reserve the car.
        </p>

        <div className="dates slip" style={{ margin: '20px 0', border: '1px solid var(--rule)' }}>
          <div className="dates__row" style={{ padding: '12px 20px', gap: '12px 20px' }}>
            <div className="field" style={{ marginBottom: 0, flex: '1 1 200px' }}>
              <label htmlFor="saved-from">Pick-up</label>
              <input
                className="input"
                id="saved-from"
                type="datetime-local"
                value={startDate}
                onChange={(e) => updateDate('startDate', e.target.value)}
              />
            </div>
            <div className="field" style={{ marginBottom: 0, flex: '1 1 200px' }}>
              <label htmlFor="saved-to">Return</label>
              <input
                className="input"
                id="saved-to"
                type="datetime-local"
                value={endDate}
                onChange={(e) => updateDate('endDate', e.target.value)}
              />
            </div>
            <div className="field-read" style={{ alignSelf: 'center' }}>
              <small>Checking availability</small>
              <b>{dateRangeValid ? `${dayCount} ${dayCount === 1 ? 'day' : 'days'}` : 'Invalid dates'}</b>
            </div>
          </div>
        </div>

        {!dateRangeValid && <Alert>Return date must be after pick-up date.</Alert>}
        {loadError && <Alert>{loadError}</Alert>}
        {actionError && <Alert>{actionError}</Alert>}

        {loading ? (
          <Spinner label="Loading saved cars…" />
        ) : items.length === 0 && !loadError ? (
          <div className="slip slip--pad">
            <h3>No saved cars</h3>
            <p className="muted" style={{ margin: '6px 0 14px' }}>
              On any car page, choose &ldquo;Save this car for later&rdquo; and it shows up here.
            </p>
            <Link className="btn btn--primary" to={`/catalog${dateQuery}`}>
              Browse cars
            </Link>
          </div>
        ) : (
          <div className="grid">
            {items.map((car) => {
              const isBusy = busyCarId === car.carId
              return (
                <div key={car.carId} className={`model ${car.isAvailable ? '' : 'is-out'}`.trim()}>
                  <div className="model__img" style={{ color: '#22303a' }}>
                    {car.primaryImageUrl ? (
                      <img src={car.primaryImageUrl} alt={`${car.brandName} ${car.modelName}`} />
                    ) : (
                      <CarSilhouette shape="hatch" />
                    )}
                  </div>
                  <div className="model__body">
                    <div className="row row--between">
                      <h3>
                        {car.brandName} {car.modelName} {car.modelYear}
                      </h3>
                      <KeyTag label={car.licensePlate} size="sm" />
                    </div>
                    <span className="muted">
                      {car.features.map((f) => f.name).join(', ') || `${car.seats} seats`}
                    </span>
                    <p className="model__price">
                      <b>{formatLei(car.dailyRate)}</b> a day
                    </p>
                    <p style={{ margin: '8px 0 14px' }}>
                      <span className={`stamp ${car.isAvailable ? 'stamp--ok' : 'stamp--no'}`}>
                        {car.isAvailable ? 'Free for your dates' : 'Unavailable for selected dates'}
                      </span>
                    </p>
                    <div className="stack" style={{ marginTop: 'auto', gap: 8 }}>
                      <button
                        type="button"
                        className="btn btn--primary btn--block"
                        disabled={!car.isAvailable || !dateRangeValid || isBusy}
                        onClick={() => void handleMoveToCart(car)}
                      >
                        {isBusy ? 'Moving…' : 'Move to cart'}
                      </button>
                      <div className="row row--between">
                        <Link className="btn" to={`/cars/${car.carId}${dateQuery}`}>
                          See this car
                        </Link>
                        <button
                          className="btn btn--quiet"
                          type="button"
                          disabled={isBusy}
                          onClick={() => void handleRemove(car.carId)}
                        >
                          Remove
                        </button>
                      </div>
                    </div>
                  </div>
                </div>
              )
            })}
          </div>
        )}
      </div>
    </div>
  )
}
