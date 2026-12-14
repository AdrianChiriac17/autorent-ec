import { useEffect, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { Alert } from '../components/Alert'
import { KeyTag } from '../components/KeyTag'
import { Spinner } from '../components/Spinner'
import { catalogApi } from '../features/catalog/api/catalogApi'
import { ModelCard } from '../features/catalog/components/ModelCard'
import type { CarBrand, CarModelSummary } from '../features/catalog/types'
import { calculateRentalDays, carryDateQuery, defaultRentalWindow } from '../features/catalog/utils/dates'
import { ApiError } from '../lib/http'
import { useMockStore } from '../lib/useMockStore'

export function HomePage() {
  const { dates, setDates } = useMockStore()
  const navigate = useNavigate()
  const fallback = useState(defaultRentalWindow)[0]
  const [from, setFrom] = useState(dates.from || fallback.startLocal)
  const [to, setTo] = useState(dates.to || fallback.endLocal)

  const [brands, setBrands] = useState<CarBrand[]>([])
  const [featured, setFeatured] = useState<CarModelSummary[]>([])
  const [totalModels, setTotalModels] = useState(0)
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      catalogApi.listBrands(controller.signal),
      catalogApi.listModels({ page: 1, pageSize: 6, sort: 'priceAsc' }, controller.signal),
    ])
      .then(([brandRows, modelPage]) => {
        setBrands(brandRows)
        setFeatured(modelPage.items)
        setTotalModels(modelPage.totalCount)
      })
      .catch((error: unknown) => {
        if (error instanceof DOMException && error.name === 'AbortError') return
        setLoadError(error instanceof ApiError ? error.message : 'Could not load featured fleet.')
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [])

  const dayCount = calculateRentalDays(from, to)
  const isValid = dayCount > 0

  function handleSearchSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!isValid) return
    setDates({ from, to })
    navigate(`/catalog${carryDateQuery(from, to)}`)
  }

  return (
    <>
      <section className="hero">
        <div className="wrap hero__grid">
          <div>
            <h1>Rent the exact car, not just the model.</h1>
            <p className="lede">
              Every car in our Craiova fleet is listed with its own number plate, its own equipment and its own price.
              The key you pick is the car you drive.
            </p>
            <form className="hero__form" onSubmit={handleSearchSubmit}>
              <div className="field">
                <label htmlFor="h-from">Pick-up</label>
                <input
                  className="input"
                  id="h-from"
                  type="datetime-local"
                  value={from}
                  onChange={(e) => setFrom(e.target.value)}
                  required
                />
              </div>
              <div className="field">
                <label htmlFor="h-to">Return</label>
                <input
                  className="input"
                  id="h-to"
                  type="datetime-local"
                  value={to}
                  onChange={(e) => setTo(e.target.value)}
                  required
                />
              </div>
              <p className="fine" style={{ margin: '0 0 12px', color: isValid ? undefined : 'var(--stamp-red)' }}>
                {isValid
                  ? `${dayCount} ${dayCount === 1 ? 'day' : 'days'}. A started day counts as a full day.`
                  : 'The return must be after the pick-up.'}
              </p>
              <button className="btn btn--primary" type="submit" disabled={!isValid}>
                Show cars for these dates
              </button>
            </form>
          </div>
          <div>
            <img src="/images/cars/logan.png" alt="Silver Dacia Logan" />
            <div className="hero__keys" aria-label="Some of the cars in the fleet">
              <KeyTag label="DJ-01-ARC" />
              <KeyTag label="DJ-02-ARC" />
              <KeyTag label="DJ-07-ARC" />
              <KeyTag label={totalModels > 0 ? `${totalModels} models in fleet` : 'Craiova fleet'} out style={{ color: 'var(--ink-2)' }} />
            </div>
          </div>
        </div>
      </section>

      <div className="page" style={{ paddingTop: 8 }}>
        <div className="wrap">
          {brands.length > 0 && (
            <section className="band">
              <h2>Browse by brand</h2>
              <div className="tiles">
                {brands.map((brand) => (
                  <Link key={brand.id} className="tile slip" to={`/brands/${brand.id}`}>
                    <b>{brand.name}</b>
                    <span className="muted">
                      {brand.modelCount} {brand.modelCount === 1 ? 'model' : 'models'} in fleet
                    </span>
                  </Link>
                ))}
              </div>
            </section>
          )}

          <section className="band">
            <h2>How renting works</h2>
            <ol className="how">
              <li className="slip">
                <h3>Choose your dates</h3>
                <p className="muted" style={{ margin: '6px 0 0' }}>
                  We show which cars are free for exactly that interval.
                </p>
              </li>
              <li className="slip">
                <h3>Pick a key</h3>
                <p className="muted" style={{ margin: '6px 0 0' }}>
                  Compare the cars of a model by engine, gearbox and equipment. Rent up to three in one order.
                </p>
              </li>
              <li className="slip">
                <h3>Pay and collect</h3>
                <p className="muted" style={{ margin: '6px 0 0' }}>
                  Pay by card, then collect at our office, at the airport, or have the car brought to you.
                </p>
              </li>
            </ol>
          </section>

          <section className="band">
            <div className="row row--between" style={{ marginBottom: 14 }}>
              <h2>Popular models in Craiova</h2>
              <Link to="/catalog">{totalModels > 0 ? `See all ${totalModels} models` : 'See all models'}</Link>
            </div>
            {loading && <Spinner label="Loading models" />}
            {loadError && <Alert>{loadError}</Alert>}
            {!loading && !loadError && (
              <div className="grid">
                {featured.map((model) => (
                  <ModelCard key={model.id} model={model} startDate={from} endDate={to} />
                ))}
              </div>
            )}
          </section>

          <section className="band">
            <h2>Where you collect the car</h2>
            <div className="tiles">
              <div className="tile slip">
                <b>AutoRent office</b>
                <span className="muted">Str. Unirii 1, Craiova. Free.</span>
              </div>
              <div className="tile slip">
                <b>Craiova International Airport</b>
                <span className="muted">Calea Bucuresti 325. 50 lei per order.</span>
              </div>
              <div className="tile slip">
                <b>Delivery in Craiova</b>
                <span className="muted">Any address within the city. 80 lei per order.</span>
              </div>
            </div>
          </section>
        </div>
      </div>
    </>
  )
}
