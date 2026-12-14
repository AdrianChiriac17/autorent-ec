import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { CarSilhouette } from '../components/CarSilhouette'
import { KeyDots } from '../components/KeyDots'
import { KeyTag } from '../components/KeyTag'
import { computeRentalDays, formatDays, MOCK_MODELS } from '../data/mockData'
import { useMockStore } from '../lib/useMockStore'

const featuredSlugs = ['dacia-logan', 'dacia-duster', 'volkswagen-golf-8'] as const

const categoryTiles = [
  { type: 'City car', title: 'City car', text: '9 models from 140 lei a day. Easy to park on Calea Unirii.' },
  { type: 'Family saloon', title: 'Family saloon', text: '8 models from 150 lei a day. Big boot, five seats.' },
  { type: 'SUV', title: 'SUV', text: '8 models from 220 lei a day. For the road to Rânca.' },
  { type: 'Estate', title: 'Estate', text: '7 models from 210 lei a day. Up to seven seats.' },
] as const

export function HomePage() {
  const { dates, setDates } = useMockStore()
  const navigate = useNavigate()
  const [from, setFrom] = useState(dates.from)
  const [to, setTo] = useState(dates.to)

  const dayCount = computeRentalDays(from, to)
  const isValid = dayCount > 0

  const featuredModels = featuredSlugs
    .map((slug) => MOCK_MODELS.find((m) => m.slug === slug))
    .filter((m): m is NonNullable<typeof m> => m !== undefined)

  function handleSearchSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!isValid) {
      return
    }
    setDates({ from, to })
    navigate('/catalog')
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
                  ? `${formatDays(dayCount)}. A started day counts as a full day.`
                  : 'The return must be after the pick-up.'}
              </p>
              <button className="btn btn--primary" type="submit" disabled={!isValid}>
                Show cars for these dates
              </button>
            </form>
          </div>
          <div>
            <img src="/img/logan.png" alt="Silver Dacia Logan" />
            <div className="hero__keys" aria-label="Some of the cars in the fleet">
              <KeyTag label="DJ 01 ARC" />
              <KeyTag label="DJ 02 ARC" />
              <KeyTag label="DJ 05 ARC" />
              <KeyTag label="DJ 08 ARC" />
              <KeyTag label="42 keys in all" out style={{ color: 'var(--ink-2)' }} />
            </div>
          </div>
        </div>
      </section>

      <div className="page" style={{ paddingTop: 8 }}>
        <div className="wrap">
          <section className="band">
            <h2>What kind of car?</h2>
            <div className="tiles">
              {categoryTiles.map((tile) => (
                <Link key={tile.type} className="tile slip" to={`/catalog?type=${encodeURIComponent(tile.type)}`}>
                  <b>{tile.title}</b>
                  <span className="muted">{tile.text}</span>
                </Link>
              ))}
            </div>
          </section>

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
              <h2>Rented most this month</h2>
              <Link to="/catalog">See all 32 models</Link>
            </div>
            <div className="grid">
              {featuredModels.map((model) => (
                <Link key={model.slug} className="model" to={`/models/${model.slug}`}>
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
                    <p className="model__price">
                      from <b>{model.basePricePerDay}</b> lei a day
                    </p>
                    <p className="model__free">
                      <KeyDots filled={model.freeCount} total={model.totalCount} /> {model.freeCount} of {model.totalCount}{' '}
                      cars free
                    </p>
                  </div>
                </Link>
              ))}
            </div>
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
