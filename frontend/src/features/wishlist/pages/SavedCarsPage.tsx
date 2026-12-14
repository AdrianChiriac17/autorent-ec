import { Link } from 'react-router'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import { formatShortDateTime, plateToParam } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

export function SavedCarsPage() {
  const { dates, savedCars, removeSavedCar } = useMockStore()

  return (
    <div className="page">
      <div className="wrap">
        <h1>Saved cars</h1>
        <p className="muted" style={{ marginTop: 8 }}>
          <span>{savedCars.length === 1 ? '1 car saved.' : `${savedCars.length} cars saved.`}</span> You save a
          specific car, so the plate stays the same.
        </p>

        <div className="dates slip" style={{ margin: '20px 0', border: '1px solid var(--rule)' }}>
          <div className="dates__row" style={{ padding: '12px 20px' }}>
            <div className="field-read">
              <small>Checked for</small>
              <b>
                {formatShortDateTime(dates.from)} to {formatShortDateTime(dates.to)}
              </b>
            </div>
            <Link className="btn" to="/">
              Change dates
            </Link>
          </div>
        </div>

        {savedCars.length === 0 ? (
          <div className="slip slip--pad">
            <h3>No saved cars</h3>
            <p className="muted" style={{ margin: '6px 0 14px' }}>
              On any car page, choose &ldquo;Save this car for later&rdquo; and it shows up here.
            </p>
            <Link className="btn btn--primary" to="/catalog">
              Browse cars
            </Link>
          </div>
        ) : (
          <div className="grid">
            {savedCars.map((car) => (
              <div key={car.plate} className={`model ${car.isFree ? '' : 'is-out'}`.trim()}>
                <div className="model__img" style={{ color: car.silhouetteColor }}>
                  {car.image ? <img src={car.image} alt={car.modelName} /> : <CarSilhouette shape={car.silhouette} />}
                </div>
                <div className="model__body">
                  <div className="row row--between">
                    <h3>{car.modelName}</h3>
                    <KeyTag label={car.plate} size="sm" />
                  </div>
                  <span className="muted">{car.featuresSummary}</span>
                  <p className="model__price">
                    <b>{car.dailyRate}</b> lei a day
                  </p>
                  <p style={{ margin: '8px 0 14px' }}>
                    <span className={`stamp ${car.isFree ? 'stamp--ok' : 'stamp--no'}`}>{car.statusText}</span>
                  </p>
                  <div className="row" style={{ marginTop: 'auto' }}>
                    <Link className="btn" to={`/cars/${plateToParam(car.plate)}`}>
                      See this car
                    </Link>
                    <button
                      className="btn btn--quiet"
                      type="button"
                      onClick={() => removeSavedCar(car.plate)}
                    >
                      Remove
                    </button>
                  </div>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  )
}
