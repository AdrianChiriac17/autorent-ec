import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyDots } from '../../../components/KeyDots'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { formatShortDate } from '../../cart/utils/format'
import { catalogApi } from '../../catalog/api/catalogApi'
import type { CarModelDetail, CarSummary, FeatureDefinition } from '../../catalog/types'
import { calculateRentalDays, carryDateQuery, localInputToIsoUtc, parseFeatureIdList } from '../../catalog/utils/dates'
import { reviewsApi } from '../../reviews/api/reviewsApi'
import type { ModelReviewsResponse } from '../../reviews/types'
import { FeatureFilterSidebar } from '../components/FeatureFilterSidebar'

type ModelState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; model: CarModelDetail; definitions: FeatureDefinition[] }

type CarsState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; cars: CarSummary[] }

export function ModelPage() {
  const { id } = useParams<{ id: string }>()
  const modelId = Number(id)
  const [params, setParams] = useSearchParams()
  const { state: auth } = useAuth()

  const startDate = params.get('startDate') ?? ''
  const endDate = params.get('endDate') ?? ''
  const selectedFeatureIds = useMemo(() => parseFeatureIdList(params.get('featureIds')), [params])

  const [loadedModel, setLoadedModel] = useState<{ key: string; state: Exclude<ModelState, { status: 'loading' }> } | null>(null)
  const [loadedCars, setLoadedCars] = useState<{ key: string; state: Exclude<CarsState, { status: 'loading' }> } | null>(null)
  const [imageSelection, setImageSelection] = useState<{ modelKey: string; index: number }>({ modelKey: '', index: 0 })

  const [reviewPage, setReviewPage] = useState(1)
  const [reviewsData, setReviewsData] = useState<ModelReviewsResponse | null>(null)
  const [reviewsError, setReviewsError] = useState<string | null>(null)
  const [rating, setRating] = useState(5)
  const [comment, setComment] = useState('')
  const [submittingReview, setSubmittingReview] = useState(false)
  const [submitReviewError, setSubmitReviewError] = useState<string | null>(null)

  const validModelId = Number.isInteger(modelId) && modelId > 0
  const dateRangeValid = !startDate || !endDate || startDate < endDate
  const isoStart = dateRangeValid && startDate && endDate ? localInputToIsoUtc(startDate) : undefined
  const isoEnd = dateRangeValid && startDate && endDate ? localInputToIsoUtc(endDate) : undefined

  const modelKey = `${modelId}|${isoStart ?? ''}|${isoEnd ?? ''}`
  const carsKey = `${modelId}|${selectedFeatureIds.join(',')}|${isoStart ?? ''}|${isoEnd ?? ''}`

  useEffect(() => {
    if (!validModelId || !dateRangeValid) {
      return
    }

    const controller = new AbortController()

    Promise.all([
      catalogApi.getModel(modelId, { startDate: isoStart, endDate: isoEnd }, controller.signal),
      catalogApi.listFeatureDefinitions(controller.signal),
    ])
      .then(([modelData, featureDefs]) => {
        setLoadedModel({ key: modelKey, state: { status: 'ready', model: modelData, definitions: featureDefs } })
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        const message = err instanceof ApiError ? err.message : 'Failed to load model details.'
        setLoadedModel({ key: modelKey, state: { status: 'error', message } })
      })

    return () => controller.abort()
  }, [modelId, validModelId, isoStart, isoEnd, dateRangeValid, modelKey])

  useEffect(() => {
    if (!validModelId || !dateRangeValid) {
      return
    }

    const controller = new AbortController()

    catalogApi
      .listCars(
        {
          carModelId: modelId,
          featureIds: selectedFeatureIds,
          startDate: isoStart,
          endDate: isoEnd,
        },
        controller.signal,
      )
      .then((carList) => setLoadedCars({ key: carsKey, state: { status: 'ready', cars: carList } }))
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        const message = err instanceof ApiError ? err.message : 'Failed to filter cars.'
        setLoadedCars({ key: carsKey, state: { status: 'error', message } })
      })

    return () => controller.abort()
  }, [modelId, validModelId, selectedFeatureIds, isoStart, isoEnd, dateRangeValid, carsKey])

  useEffect(() => {
    if (!validModelId) {
      return
    }

    const controller = new AbortController()
    reviewsApi
      .listForModel(modelId, { page: reviewPage, pageSize: 10 }, controller.signal)
      .then((data) => {
        setReviewsData(data)
        setReviewsError(null)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setReviewsError(err instanceof ApiError ? err.message : 'Could not load reviews.')
      })

    return () => controller.abort()
  }, [modelId, validModelId, reviewPage, auth.status])

  async function handleReviewSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!validModelId) return
    setSubmittingReview(true)
    setSubmitReviewError(null)
    try {
      await reviewsApi.createForModel(modelId, {
        rating,
        comment: comment.trim() || null,
      })
      setComment('')
      setReviewPage(1)
      const refreshed = await reviewsApi.listForModel(modelId, { page: 1, pageSize: 10 })
      setReviewsData(refreshed)
    } catch (err: unknown) {
      setSubmitReviewError(err instanceof ApiError ? err.message : 'Could not submit your review.')
    } finally {
      setSubmittingReview(false)
    }
  }

  const modelState: ModelState = !validModelId
    ? { status: 'error', message: 'Invalid model identifier.' }
    : !dateRangeValid
      ? { status: 'error', message: 'Return date must be after pick-up date.' }
      : loadedModel?.key === modelKey
        ? loadedModel.state
        : { status: 'loading' }

  const carsState: CarsState = !validModelId || !dateRangeValid
    ? { status: 'error', message: 'Cannot load cars for invalid parameters.' }
    : loadedCars?.key === carsKey
      ? loadedCars.state
      : { status: 'loading' }

  function updateFeatureFilter(nextIds: number[]) {
    const next = new URLSearchParams(params)
    if (nextIds.length > 0) next.set('featureIds', nextIds.join(','))
    else next.delete('featureIds')
    setParams(next, { replace: true })
  }

  function updateDate(key: 'startDate' | 'endDate', value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(key, value)
    else next.delete(key)
    setParams(next, { replace: true })
  }

  if (modelState.status === 'loading') {
    return (
      <div className="page">
        <Spinner label="Loading model details" />
      </div>
    )
  }

  if (modelState.status === 'error') {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <Alert>{modelState.message}</Alert>
          <Link to="/catalog" className="btn">
            ← Back to catalog
          </Link>
        </div>
      </div>
    )
  }

  const { model, definitions } = modelState
  const activeImageIdx = imageSelection.modelKey === modelKey ? imageSelection.index : 0
  const activeImage = model.images[activeImageIdx] ?? model.images[0]
  const availableDefinitionIds = new Set(model.availableFeatures.map((f) => f.featureDefinitionId))
  const rentalDays = startDate && endDate ? calculateRentalDays(startDate, endDate) : 0
  const dateQuery = carryDateQuery(startDate, endDate)
  const displayRating = reviewsData ? reviewsData.averageRating : model.averageRating
  const displayReviewCount = reviewsData ? reviewsData.reviewCount : model.reviewCount

  return (
    <div className="page" style={{ paddingBottom: 0 }}>
      <div className="wrap">
        <p className="crumbs">
          <Link to={`/catalog${dateQuery}`}>Cars</Link> /{' '}
          <Link to={`/brands/${model.brandId}${dateQuery}`}>{model.brandName}</Link> / {model.name}
        </p>

        <div className="car" style={{ marginTop: 0 }}>
          <div>
            <div className="slip photo">
              {activeImage ? (
                <img src={activeImage.imageUrl} alt={`${model.brandName} ${model.name}`} />
              ) : (
                <span className="muted">No image</span>
              )}
            </div>
            {model.images.length > 1 && (
              <div className="thumbs">
                {model.images.map((img, index) => (
                  <button
                    key={img.id}
                    type="button"
                    aria-pressed={index === activeImageIdx}
                    onClick={() => setImageSelection({ modelKey, index })}
                  >
                    <img src={img.imageUrl} alt={`${model.name} view ${index + 1}`} />
                  </button>
                ))}
              </div>
            )}
          </div>

          <div>
            <h1>
              {model.brandName} {model.name} {model.modelYear}
            </h1>
            <p className="muted" style={{ marginTop: 8 }}>
              {model.seats} seats.
              {displayRating !== null && (
                <>
                  {' '}
                  <span className="stars" aria-hidden="true">
                    ★
                  </span>{' '}
                  {displayRating.toFixed(1)} from {displayReviewCount}{' '}
                  {displayReviewCount === 1 ? 'review' : 'reviews'}.
                </>
              )}
            </p>
            {model.description && (
              <p className="lede" style={{ marginTop: 14 }}>
                {model.description}
              </p>
            )}
            <p style={{ marginTop: 18 }}>
              from <b className="num" style={{ fontSize: '2.25rem', fontWeight: 800 }}>{Math.round(model.basePricePerDay)}</b>{' '}
              lei a day, depending on the car you pick.
            </p>

            <div className="slip slip--pad" style={{ marginTop: 18 }}>
              <div className="cols2">
                <div className="field">
                  <label htmlFor="model-from">Pick-up</label>
                  <input
                    id="model-from"
                    type="datetime-local"
                    className="input"
                    value={startDate}
                    onChange={(e) => updateDate('startDate', e.target.value)}
                  />
                </div>
                <div className="field">
                  <label htmlFor="model-to">Return</label>
                  <input
                    id="model-to"
                    type="datetime-local"
                    className="input"
                    value={endDate}
                    onChange={(e) => updateDate('endDate', e.target.value)}
                  />
                </div>
              </div>
              <p style={{ margin: '6px 0 0' }}>
                <KeyDots filled={model.availableCarCount} total={model.totalCarCount} /> {model.availableCarCount} of{' '}
                {model.totalCarCount} cars free
                {rentalDays > 0 ? ` for ${rentalDays} ${rentalDays === 1 ? 'day' : 'days'}.` : '.'}
              </p>
            </div>
          </div>
        </div>

        <section className="band">
          <h2>Filter {model.name} cars by equipment</h2>
          <div className="catalog" style={{ marginTop: 14 }}>
            <FeatureFilterSidebar
              definitions={definitions}
              selectedIds={selectedFeatureIds}
              availableDefinitionIds={availableDefinitionIds}
              onChange={updateFeatureFilter}
            />

            <div>
              {carsState.status === 'loading' && <Spinner label="Filtering cars" />}
              {carsState.status === 'error' && <Alert>{carsState.message}</Alert>}
              {carsState.status === 'ready' && carsState.cars.length === 0 && (
                <div className="slip slip--pad">
                  <p>No {model.name} units match those equipment filters.</p>
                  <button type="button" className="btn" onClick={() => updateFeatureFilter([])}>
                    Reset equipment filters
                  </button>
                </div>
              )}
              {carsState.status === 'ready' && carsState.cars.length > 0 && (
                <div className="stack">
                  {carsState.cars.map((car) => (
                    <div key={car.id} className="slip slip--pad row row--between">
                      <div>
                        <div className="row" style={{ gap: 12 }}>
                          <KeyTag label={car.licensePlate} out={!car.isAvailable} />
                          <span className={`stamp ${car.isAvailable ? 'stamp--ok' : 'stamp--no'}`}>
                            {car.isAvailable ? 'Free for your dates' : 'Unavailable for dates'}
                          </span>
                        </div>
                        <p className="muted" style={{ marginTop: 10, marginBottom: 0 }}>
                          {car.features
                            .map((f) => `${f.name}${f.extraPricePerDay > 0 ? ` (+${f.extraPricePerDay} lei)` : ''}`)
                            .join(' · ')}
                        </p>
                      </div>
                      <div className="row" style={{ gap: 16 }}>
                        <b className="num" style={{ fontSize: '1.375rem' }}>
                          {Math.round(car.dailyRate)} lei / day
                        </b>
                        {car.isAvailable ? (
                          <Link className="btn btn--primary" to={`/cars/${car.id}${dateQuery}`}>
                            Select car
                          </Link>
                        ) : (
                          <button type="button" className="btn" disabled>
                            Unavailable
                          </button>
                        )}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </section>
      </div>

      {carsState.status === 'ready' && carsState.cars.length > 0 && (
        <section className="board" aria-labelledby="board-title">
          <div className="wrap">
            <h2 id="board-title">
              {carsState.cars.length} {model.name} {carsState.cars.length === 1 ? 'car' : 'cars'} on the board
            </h2>
            <p>Each key is one car. Prices differ because each car is fitted differently.</p>
            <div className="board__hooks">
              {carsState.cars.map((car) => (
                <Link
                  key={car.id}
                  className={`hook ${car.isAvailable ? '' : 'is-out'}`.trim()}
                  to={`/cars/${car.id}${dateQuery}`}
                >
                  <KeyTag label={car.licensePlate} out={!car.isAvailable} />
                  <small>{car.features.map((f) => f.name).join(', ')}</small>
                  <b className="num">{Math.round(car.dailyRate)} lei a day</b>
                  <em>{car.isAvailable ? 'Free for your dates' : 'Unavailable for dates'}</em>
                </Link>
              ))}
            </div>
          </div>
        </section>
      )}

      <div className="wrap" style={{ paddingBottom: 72 }}>
        {model.availableFeatures.length > 0 && (
          <section className="band" style={{ maxWidth: 720 }}>
            <h2>What can be fitted to a {model.name}</h2>
            <div className="slip slip--pad">
              <table className="fitted">
                <tbody>
                  {model.availableFeatures.map((feat) => (
                    <tr key={feat.carFeatureId}>
                      <th>{feat.featureGroup}</th>
                      <td>{feat.name}</td>
                      <td className="num">
                        {feat.extraPricePerDay === 0 ? 'included' : `+ ${feat.extraPricePerDay} lei a day`}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <p className="fine">Equipment is fixed per car. You choose a car that already has what you want.</p>
          </section>
        )}

        <section className="band" style={{ maxWidth: 720 }} aria-labelledby="reviews-heading">
          <div className="row row--between" style={{ marginBottom: 14 }}>
            <h2 id="reviews-heading" style={{ margin: 0 }}>
              Customer reviews
            </h2>
            {displayRating !== null && (
              <span className="muted">
                <span className="stars" aria-hidden="true">
                  ★
                </span>{' '}
                {displayRating.toFixed(1)} ({displayReviewCount}{' '}
                {displayReviewCount === 1 ? 'verified rental' : 'verified rentals'})
              </span>
            )}
          </div>

          {reviewsData?.canReview && (
            <form className="slip slip--pad stack" style={{ marginBottom: 18 }} onSubmit={(e) => void handleReviewSubmit(e)}>
              <h3 style={{ margin: 0 }}>Leave a review</h3>
              <p className="muted" style={{ margin: 0 }}>
                You completed a rental for {model.brandName} {model.name}. Share how it drove.
              </p>
              {submitReviewError && <Alert>{submitReviewError}</Alert>}
              <fieldset className="field" style={{ border: 0, padding: 0, margin: 0 }}>
                <legend>Rating</legend>
                <div className="starpick">
                  {[5, 4, 3, 2, 1].map((value) => (
                    <span key={value}>
                      <input
                        id={`rate-${value}`}
                        type="radio"
                        name="rating"
                        value={value}
                        checked={rating === value}
                        onChange={() => setRating(value)}
                      />
                      <label htmlFor={`rate-${value}`} aria-label={`${value} ${value === 1 ? 'star' : 'stars'}`}>
                        ★
                      </label>
                    </span>
                  ))}
                </div>
              </fieldset>
              <div className="field" style={{ marginBottom: 0 }}>
                <label htmlFor="review-comment">Comment (optional)</label>
                <textarea
                  id="review-comment"
                  className="input"
                  rows={3}
                  maxLength={2000}
                  placeholder="Condition of the car, pick-up speed, comfort..."
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                />
              </div>
              <div>
                <button type="submit" className="btn btn--primary" disabled={submittingReview}>
                  {submittingReview ? 'Submitting…' : 'Submit review'}
                </button>
              </div>
            </form>
          )}

          {reviewsData?.hasReviewed && (
            <p className="fine" style={{ marginBottom: 14 }}>
              Thank you — your verified review for {model.brandName} {model.name} is published below.
            </p>
          )}

          {auth.status === 'authenticated' && reviewsData && !reviewsData.canReview && !reviewsData.hasReviewed && (
            <p className="fine" style={{ marginBottom: 14 }}>
              Reviews unlock automatically once you complete a rental for a {model.name}.
            </p>
          )}

          {reviewsError && <Alert>{reviewsError}</Alert>}

          {reviewsData && reviewsData.items.length === 0 ? (
            <div className="slip slip--pad">
              <p className="muted" style={{ margin: 0 }}>
                No customer reviews yet for {model.brandName} {model.name}.
              </p>
            </div>
          ) : (
            reviewsData && (
              <div className="slip slip--pad">
                {reviewsData.items.map((review) => (
                  <article key={review.id} className="review">
                    <div className="row row--between">
                      <b>{review.authorName}</b>
                      <span className="muted">{formatShortDate(review.rentalEndDate)}</span>
                    </div>
                    <p style={{ margin: '4px 0' }}>
                      <span className="stars" aria-label={`${review.rating} of 5 stars`}>
                        {'★'.repeat(review.rating)}
                        {'☆'.repeat(5 - review.rating)}
                      </span>
                    </p>
                    {review.comment && <p style={{ margin: 0 }}>{review.comment}</p>}
                  </article>
                ))}
                {reviewsData.totalPages > 1 && (
                  <nav aria-label="Reviews pagination" className="pager">
                    <span className="muted">
                      Page {reviewsData.page} of {reviewsData.totalPages}
                    </span>
                    <div className="row">
                      <button
                        type="button"
                        disabled={reviewPage <= 1}
                        onClick={() => setReviewPage((p) => p - 1)}
                      >
                        ← Previous
                      </button>
                      <button
                        type="button"
                        disabled={reviewPage >= reviewsData.totalPages}
                        onClick={() => setReviewPage((p) => p + 1)}
                      >
                        Next →
                      </button>
                    </div>
                  </nav>
                )}
              </div>
            )
          )}
        </section>
      </div>
    </div>
  )
}
