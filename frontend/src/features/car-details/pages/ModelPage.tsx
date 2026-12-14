import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyDots } from '../../../components/KeyDots'
import { KeyTag } from '../../../components/KeyTag'
import {
  computeRentalDays,
  findModelBySlug,
  formatDays,
  formatShortDateTime,
  getCarsForModel,
  plateToParam,
} from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

export function ModelPage() {
  const { slug } = useParams()
  const { dates } = useMockStore()
  const model = findModelBySlug(slug)
  const fleetCars = getCarsForModel(model)
  const gallery = model.gallery ?? []

  const [selectedPhotoIdx, setSelectedPhotoIdx] = useState(0)
  const [onlyFree, setOnlyFree] = useState(false)

  const dayCount = Math.max(1, computeRentalDays(dates.from, dates.to))
  const freeCars = fleetCars.filter((c) => c.freeForDefaultDates)
  const shownCars = onlyFree ? freeCars : fleetCars
  const activePhoto = gallery[selectedPhotoIdx] ?? gallery[0]

  return (
    <div className="page" style={{ paddingBottom: 0 }}>
      <div className="wrap">
        <p className="crumbs">
          <Link to="/catalog">Cars</Link> / {model.name}
        </p>

        <div className="car" style={{ marginTop: 0 }}>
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
          </div>

          <div>
            <h1>
              {model.name} {model.year}
            </h1>
            <p className="muted" style={{ marginTop: 8 }}>
              {model.type}, {model.seats} seats.{' '}
              <span className="stars" aria-hidden="true">
                ★
              </span>{' '}
              {model.rating.toFixed(1)} from {model.reviewCount} reviews.
            </p>
            <p className="lede" style={{ marginTop: 14 }}>
              {model.description}
            </p>
            <p style={{ marginTop: 18 }}>
              from{' '}
              <b className="num" style={{ fontSize: '2.25rem', fontWeight: 800 }}>
                {model.basePricePerDay}
              </b>{' '}
              lei a day, depending on the car you pick.
            </p>

            <div className="slip slip--pad" style={{ marginTop: 18 }}>
              <div className="field-read">
                <small>Your dates</small>
                <b>
                  {formatShortDateTime(dates.from)} to {formatShortDateTime(dates.to)} ({formatDays(dayCount)})
                </b>
              </div>
              <p style={{ margin: '12px 0 0' }}>
                <KeyDots filled={freeCars.length} total={fleetCars.length} /> {freeCars.length} of {fleetCars.length}{' '}
                {model.name.split(' ').at(-1)}s are free for these dates.
              </p>
              <p style={{ margin: '14px 0 0' }}>
                <a className="btn btn--primary" href="#board-title">
                  Pick a {model.name.split(' ').at(-1)} below
                </a>
              </p>
            </div>
          </div>
        </div>
      </div>

      <section className="board" aria-labelledby="board-title">
        <div className="wrap">
          <div className="row row--between">
            <h2 id="board-title">
              {fleetCars.length} {model.name.split(' ').at(-1)}
              {fleetCars.length === 1 ? '' : 's'} on the board
            </h2>
            <label className="check" style={{ color: '#fff' }}>
              <input type="checkbox" checked={onlyFree} onChange={(e) => setOnlyFree(e.target.checked)} /> Hide the ones
              that are out
            </label>
          </div>
          <p>Each key is one car. Prices differ because each car is fitted differently.</p>
          <div className="board__hooks">
            {shownCars.map((car) =>
              car.freeForDefaultDates ? (
                <Link key={car.plate} className="hook" to={`/cars/${plateToParam(car.plate)}`}>
                  <KeyTag label={car.plate} />
                  <small>
                    {car.engine}, {car.transmission.toLowerCase()}
                    <br />
                    {car.features.slice(2).join(', ') || 'Standard trim'}
                  </small>
                  <b className="num">{car.dailyRate} lei a day</b>
                  <em>Free for your dates</em>
                </Link>
              ) : (
                <Link key={car.plate} className="hook is-out" to={`/cars/${plateToParam(car.plate)}`}>
                  <KeyTag label={car.plate} out />
                  <small>
                    {car.engine}, {car.transmission.toLowerCase()}
                    <br />
                    {car.features.slice(2).join(', ') || 'Standard trim'}
                  </small>
                  <b className="num">{car.dailyRate} lei a day</b>
                  <em>{car.unavailableReason ?? 'Unavailable for these dates'}</em>
                </Link>
              ),
            )}
          </div>
        </div>
      </section>

      <div className="wrap" style={{ paddingBottom: 72 }}>
        <section className="band" style={{ maxWidth: 720 }}>
          <h2>What can be fitted to a {model.name.split(' ').at(-1)}</h2>
          <div className="slip slip--pad">
            <table className="fitted">
              <tbody>
                {model.fittedOptions.map((opt, idx) => (
                  <tr key={`${opt.name}-${idx}`}>
                    <th>{opt.group}</th>
                    <td>{opt.name}</td>
                    <td className="num">{opt.priceText}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="fine">Equipment is fixed per car. You choose a car that already has what you want.</p>
        </section>

        <section className="band" style={{ maxWidth: 720 }}>
          <h2>What renters say about the {model.name.split(' ').at(-1)}</h2>
          <div className="slip slip--pad">
            {model.reviews.length === 0 ? (
              <p className="muted" style={{ margin: 0 }}>
                No reviews yet for this model.
              </p>
            ) : (
              model.reviews.map((rev) => (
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
              ))
            )}
          </div>
        </section>
      </div>
    </div>
  )
}
