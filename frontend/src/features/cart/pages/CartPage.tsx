import { useState } from 'react'
import { Link } from 'react-router'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import {
  computeRentalDays,
  EXTRA_OPTIONS,
  extraCost,
  formatDays,
  formatLei,
  formatShortDateTime,
  plateToParam,
} from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

export function CartPage() {
  const { cartItems, toggleCartExtra, updateCartItemDates, removeCartItem } = useMockStore()
  const [editingItemId, setEditingItemId] = useState<string | null>(null)
  const [draftFrom, setDraftFrom] = useState('')
  const [draftTo, setDraftTo] = useState('')

  const itemTotals = cartItems.map((item) => {
    const days = Math.max(1, computeRentalDays(item.from, item.to))
    const extrasTotal = item.extras.reduce((sum, name) => sum + extraCost(name, days), 0)
    const total = days * item.dailyRate + extrasTotal
    return { item, days, total }
  })

  const grandTotal = itemTotals.reduce((sum, entry) => sum + entry.total, 0)
  const hooksLeft = 3 - cartItems.length

  const introText =
    cartItems.length === 0
      ? 'No cars yet. All three hooks are free.'
      : `${cartItems.length === 1 ? '1 car' : `${cartItems.length} cars`}. One order can hold up to 3, so there ${
          hooksLeft === 1 ? 'is one hook' : `are ${hooksLeft} hooks`
        } left.`

  return (
    <div className="page">
      <div className="wrap">
        <h1>Your cart</h1>
        <p className="muted" style={{ marginTop: 8 }}>
          {introText}
        </p>

        <div className="hooks" role="img" aria-label={`${cartItems.length} of 3 hooks hold a key`}>
          {[0, 1, 2].map((slotIndex) => {
            const entry = cartItems[slotIndex]
            return (
              <div key={slotIndex}>
                {entry ? <KeyTag label={entry.plate} /> : <KeyTag label="Free hook" out />}
              </div>
            )
          })}
        </div>

        <div className="cart">
          <div>
            {itemTotals.map(({ item, days, total }) => {
              const isEditing = editingItemId === item.id
              return (
                <article key={item.id} className="item slip">
                  <div className="item__img" style={item.image ? undefined : { color: item.silhouetteColor }}>
                    {item.image ? (
                      <img src={item.image} alt={item.modelName} />
                    ) : (
                      <CarSilhouette shape={item.silhouette} />
                    )}
                  </div>
                  <div>
                    <div className="item__head">
                      <h2>
                        <Link to={`/cars/${plateToParam(item.plate)}`} style={{ color: 'inherit' }}>
                          {item.modelName} {item.year}
                        </Link>
                      </h2>
                      <KeyTag label={item.plate} />
                    </div>
                    <p className="muted" style={{ margin: 0 }}>
                      {item.featuresSummary}
                    </p>
                    <div className="item__when">
                      <div className="field-read">
                        <small>Pick-up</small>
                        <b>{formatShortDateTime(item.from)}</b>
                      </div>
                      <div className="field-read">
                        <small>Return</small>
                        <b>{formatShortDateTime(item.to)}</b>
                      </div>
                      <div className="field-read">
                        <small>Length</small>
                        <b>{formatDays(days)}</b>
                      </div>
                    </div>

                    {isEditing && (
                      <div className="row" style={{ marginBottom: 12 }}>
                        <input
                          className="input"
                          type="datetime-local"
                          aria-label={`Pick-up for ${item.plate}`}
                          value={draftFrom}
                          onChange={(e) => setDraftFrom(e.target.value)}
                          style={{ maxWidth: 220 }}
                        />
                        <input
                          className="input"
                          type="datetime-local"
                          aria-label={`Return for ${item.plate}`}
                          value={draftTo}
                          onChange={(e) => setDraftTo(e.target.value)}
                          style={{ maxWidth: 220 }}
                        />
                        <button
                          type="button"
                          className="btn btn--primary"
                          disabled={computeRentalDays(draftFrom, draftTo) <= 0}
                          onClick={() => {
                            updateCartItemDates(item.id, draftFrom, draftTo)
                            setEditingItemId(null)
                          }}
                        >
                          Save
                        </button>
                      </div>
                    )}

                    <ul className="item__extras">
                      {EXTRA_OPTIONS.map((opt) => {
                        const checked = item.extras.includes(opt.name)
                        return (
                          <li key={opt.name}>
                            <label className="check">
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={() => toggleCartExtra(item.id, opt.name)}
                              />{' '}
                              {opt.name}{' '}
                              <span className="price">
                                {checked
                                  ? formatLei(extraCost(opt.name, days))
                                  : `${opt.price} lei ${opt.per === 'day' ? 'a day' : 'once'}`}
                              </span>
                            </label>
                          </li>
                        )
                      })}
                    </ul>

                    <div className="item__foot">
                      <span>
                        <button
                          className="btn btn--quiet"
                          type="button"
                          onClick={() => {
                            if (isEditing) {
                              setEditingItemId(null)
                            } else {
                              setDraftFrom(item.from)
                              setDraftTo(item.to)
                              setEditingItemId(item.id)
                            }
                          }}
                        >
                          {isEditing ? 'Cancel' : 'Change dates'}
                        </button>{' '}
                        <button
                          className="btn btn--quiet"
                          type="button"
                          onClick={() => removeCartItem(item.id)}
                        >
                          Remove
                        </button>
                      </span>
                      <span>
                        <span className="muted">
                          {formatDays(days)} × {item.dailyRate} lei{item.extras.length > 0 ? ' + extras' : ''}
                        </span>{' '}
                        &nbsp;<b className="num">{formatLei(total)}</b>
                      </span>
                    </div>
                  </div>
                </article>
              )
            })}

            {cartItems.length < 3 && (
              <div className="empty-hook">
                <span>
                  {cartItems.length === 0 ? (
                    <>
                      <b>Your cart is empty.</b> <span className="muted">Pick a car and its key hangs here.</span>
                    </>
                  ) : (
                    <>
                      <b>{hooksLeft === 1 ? 'One hook left.' : `${hooksLeft} hooks left.`}</b>{' '}
                      <span className="muted">Need a second car for the grandparents?</span>
                    </>
                  )}
                </span>
                <Link className="btn" to="/catalog">
                  {cartItems.length === 0 ? 'Browse cars' : 'Add another car'}
                </Link>
              </div>
            )}
          </div>

          <aside className="sum slip" aria-label="Order summary">
            <div className="perf" aria-hidden="true" />
            <div className="sum__in">
              <h2>Summary</h2>
              <dl className="lines">
                {itemTotals.map(({ item, total }) => (
                  <div key={item.id}>
                    <dt>
                      {item.modelName}, {item.plate}
                    </dt>
                    <dd>{formatLei(total)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up place</dt>
                  <dd className="muted">chosen at checkout</dd>
                </div>
                <div className="total">
                  <dt>Total so far</dt>
                  <dd>{formatLei(grandTotal)}</dd>
                </div>
              </dl>

              <p style={{ margin: '18px 0 0' }}>
                {cartItems.length > 0 ? (
                  <Link className="btn btn--primary btn--block" to="/checkout">
                    Go to checkout
                  </Link>
                ) : (
                  <button type="button" className="btn btn--primary btn--block" disabled>
                    Go to checkout
                  </button>
                )}
              </p>

              {cartItems.length > 0 && (
                <>
                  <hr />
                  <p style={{ margin: 0 }}>
                    <span className="stamp stamp--ok">
                      {cartItems.length === 1 ? 'This car is free' : 'All cars are free'}
                    </span>
                  </p>
                </>
              )}
              <p className="fine">
                Checked just now. We check again at checkout, and a car is held for you only once you start paying.
              </p>
              <p className="fine">
                Pick-up at the AutoRent office is free. The airport is 50 lei and delivery in Craiova is 80 lei.
              </p>
            </div>
          </aside>
        </div>
      </div>
    </div>
  )
}
