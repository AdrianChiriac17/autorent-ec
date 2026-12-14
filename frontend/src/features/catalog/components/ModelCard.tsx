import { Link } from 'react-router'
import { KeyDots } from '../../../components/KeyDots'
import type { CarModelSummary } from '../types'
import { carryDateQuery } from '../utils/dates'

type Props = {
  model: CarModelSummary
  startDate?: string
  endDate?: string
}

export function ModelCard({ model, startDate = '', endDate = '' }: Props) {
  const query = carryDateQuery(startDate, endDate)
  const outOfStock = model.availableCarCount === 0
  const displayPrice = model.minDailyRate > model.basePricePerDay ? model.minDailyRate : model.basePricePerDay

  return (
    <Link to={`/models/${model.id}${query}`} className={`model ${outOfStock ? 'is-out' : ''}`.trim()}>
      <div className="model__img">
        {model.primaryImageUrl ? (
          <img src={model.primaryImageUrl} alt={`${model.brandName} ${model.name}`} loading="lazy" />
        ) : (
          <span className="muted">No image</span>
        )}
      </div>
      <div className="model__body">
        <h3>
          {model.brandName} {model.name}
        </h3>
        <span className="muted">
          {model.modelYear}, {model.seats} seats
        </span>
        {model.averageRating !== null && (
          <span className="muted">
            <span className="stars" aria-hidden="true">
              ★
            </span>{' '}
            {model.averageRating.toFixed(1)} from {model.reviewCount} reviews
          </span>
        )}
        <p className="model__price">
          from <b>{Math.round(displayPrice)}</b> lei a day
        </p>
        <p className="model__free">
          <KeyDots filled={model.availableCarCount} total={model.totalCarCount} />{' '}
          {outOfStock
            ? 'None free for these dates'
            : `${model.availableCarCount} of ${model.totalCarCount} ${model.totalCarCount === 1 ? 'car' : 'cars'} free`}
        </p>
      </div>
    </Link>
  )
}
