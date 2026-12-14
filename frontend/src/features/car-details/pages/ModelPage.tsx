import { useEffect, useMemo, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { Alert } from '../../../components/Alert'
import { KeyDots } from '../../../components/KeyDots'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { catalogApi } from '../../catalog/api/catalogApi'
import type { CarModelDetail, CarSummary, FeatureDefinition } from '../../catalog/types'
import { calculateRentalDays, carryDateQuery, localInputToIsoUtc, parseFeatureIdList } from '../../catalog/utils/dates'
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

  const startDate = params.get('startDate') ?? ''
  const endDate = params.get('endDate') ?? ''
  const selectedFeatureIds = useMemo(() => parseFeatureIdList(params.get('featureIds')), [params])

  const [loadedModel, setLoadedModel] = useState<{ key: string; state: Exclude<ModelState, { status: 'loading' }> } | null>(null)
  const [loadedCars, setLoadedCars] = useState<{ key: string; state: Exclude<CarsState, { status: 'loading' }> } | null>(null)
  const [imageSelection, setImageSelection] = useState<{ modelKey: string; index: number }>({ modelKey: '', index: 0 })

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
              {model.averageRating !== null && (
                <>
                  {' '}
                  <span className="stars" aria-hidden="true">
                    ★
                  </span>{' '}
                  {model.averageRating.toFixed(1)} from {model.reviewCount} reviews.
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

      {model.availableFeatures.length > 0 && (
        <div className="wrap" style={{ paddingBottom: 72 }}>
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
        </div>
      )}
    </div>
  )
}
