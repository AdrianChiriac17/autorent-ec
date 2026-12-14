import { useState } from 'react'
import { Link } from 'react-router'
import { Alert } from '../../../components/Alert'
import { CarSilhouette } from '../../../components/CarSilhouette'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { ApiError } from '../../../lib/http'
import { useAuth } from '../../auth/hooks/useAuth'
import { useCart } from '../hooks/useCart'
import type { CartItem } from '../types'
import {
  formatDays,
  formatLei,
  formatShortDateTime,
  fromDateTimeLocalValue,
  plateToParam,
  toDateTimeLocalValue,
} from '../utils/format'

export function CartPage() {
  const { state: auth } = useAuth()
  const { state: cartState, refresh, updateItem, removeItem } = useCart()
  const [editingItemId, setEditingItemId] = useState<number | null>(null)
  const [draftFrom, setDraftFrom] = useState('')
  const [draftTo, setDraftTo] = useState('')
  const [busyItemId, setBusyItemId] = useState<number | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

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
            <h1>Your cart</h1>
            <p className="muted" style={{ marginTop: 8 }}>
              Log in to view your saved cart and add cars for your trip.
            </p>
            <div className="row" style={{ marginTop: 16 }}>
              <Link className="btn btn--primary" to="/login" state={{ from: '/cart' }}>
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

  if (cartState.status === 'loading' && !cartState.cart) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading your cart…" />
        </div>
      </div>
    )
  }

  if (cartState.status === 'error' && !cartState.cart) {
    return (
      <div className="page">
        <div className="wrap" style={{ maxWidth: 640 }}>
          <Alert>{cartState.error}</Alert>
          <button type="button" className="btn" style={{ marginTop: 12 }} onClick={() => void refresh()}>
            Try again
          </button>
        </div>
      </div>
    )
  }

  const cart = cartState.cart
  const items = cart?.items ?? []
  const maxItems = cart?.maxItems ?? 3
  const availableExtras = cart?.availableExtraOptions ?? []
  const hooksLeft = Math.max(0, maxItems - items.length)

  const introText =
    items.length === 0
      ? 'No cars yet. All three hooks are free.'
      : `${items.length === 1 ? '1 car' : `${items.length} cars`}. One order can hold up to ${maxItems}, so there ${
          hooksLeft === 1 ? 'is one hook' : `are ${hooksLeft} hooks`
        } left.`

  async function handleToggleExtra(item: CartItem, extraOptionId: number) {
    setBusyItemId(item.id)
    setActionError(null)
    const currentIds = item.extraOptions.map((e) => e.extraOptionId)
    const nextIds = currentIds.includes(extraOptionId)
      ? currentIds.filter((id) => id !== extraOptionId)
      : [...currentIds, extraOptionId]

    try {
      await updateItem(item.id, {
        startDate: item.startDate,
        endDate: item.endDate,
        extraOptionIds: nextIds,
      })
    } catch (error: unknown) {
      setActionError(error instanceof ApiError ? error.message : 'Could not update extra options.')
    } finally {
      setBusyItemId(null)
    }
  }

  async function handleSaveDates(item: CartItem) {
    setBusyItemId(item.id)
    setActionError(null)
    try {
      await updateItem(item.id, {
        startDate: fromDateTimeLocalValue(draftFrom),
        endDate: fromDateTimeLocalValue(draftTo),
        extraOptionIds: item.extraOptions.map((e) => e.extraOptionId),
      })
      setEditingItemId(null)
    } catch (error: unknown) {
      setActionError(error instanceof ApiError ? error.message : 'Could not update rental dates.')
    } finally {
      setBusyItemId(null)
    }
  }

  async function handleRemove(itemId: number) {
    setBusyItemId(itemId)
    setActionError(null)
    try {
      await removeItem(itemId)
    } catch (error: unknown) {
      setActionError(error instanceof ApiError ? error.message : 'Could not remove car from cart.')
    } finally {
      setBusyItemId(null)
    }
  }

  const draftValid =
    draftFrom.length > 0 &&
    draftTo.length > 0 &&
    new Date(draftTo).getTime() > new Date(draftFrom).getTime()

  return (
    <div className="page">
      <div className="wrap">
        <h1>Your cart</h1>
        <p className="muted" style={{ marginTop: 8 }}>
          {introText}
        </p>

        {actionError && (
          <div style={{ marginTop: 12 }}>
            <Alert>{actionError}</Alert>
          </div>
        )}

        <div className="hooks" role="img" aria-label={`${items.length} of ${maxItems} hooks hold a key`}>
          {Array.from({ length: maxItems }, (_, slotIndex) => {
            const entry = items[slotIndex]
            return (
              <div key={slotIndex}>
                {entry ? <KeyTag label={entry.licensePlate} /> : <KeyTag label="Free hook" out />}
              </div>
            )
          })}
        </div>

        <div className="cart">
          <div>
            {items.map((item) => {
              const isEditing = editingItemId === item.id
              const isBusy = busyItemId === item.id
              const fullModelName = `${item.brandName} ${item.modelName}`
              const featuresSummary = item.features.map((f) => f.name).join(' · ')

              return (
                <article key={item.id} className="item slip">
                  <div className="item__img">
                    {item.imageUrl ? (
                      <img src={item.imageUrl} alt={fullModelName} />
                    ) : (
                      <CarSilhouette shape="hatch" />
                    )}
                  </div>
                  <div>
                    <div className="item__head">
                      <h2>
                        <Link to={`/cars/${plateToParam(item.licensePlate)}`} style={{ color: 'inherit' }}>
                          {fullModelName} {item.modelYear}
                        </Link>
                      </h2>
                      <KeyTag label={item.licensePlate} />
                    </div>
                    {featuresSummary && (
                      <p className="muted" style={{ margin: 0 }}>
                        {featuresSummary}
                      </p>
                    )}

                    {!item.isAvailable && item.unavailableReason && (
                      <div style={{ marginTop: 10 }}>
                        <Alert>{item.unavailableReason}</Alert>
                      </div>
                    )}

                    <div className="item__when">
                      <div className="field-read">
                        <small>Pick-up</small>
                        <b>{formatShortDateTime(item.startDate)}</b>
                      </div>
                      <div className="field-read">
                        <small>Return</small>
                        <b>{formatShortDateTime(item.endDate)}</b>
                      </div>
                      <div className="field-read">
                        <small>Length</small>
                        <b>{formatDays(item.rentalDays)}</b>
                      </div>
                    </div>

                    {isEditing && (
                      <div className="row" style={{ marginBottom: 12 }}>
                        <input
                          className="input"
                          type="datetime-local"
                          aria-label={`Pick-up for ${item.licensePlate}`}
                          value={draftFrom}
                          onChange={(e) => setDraftFrom(e.target.value)}
                          style={{ maxWidth: 220 }}
                        />
                        <input
                          className="input"
                          type="datetime-local"
                          aria-label={`Return for ${item.licensePlate}`}
                          value={draftTo}
                          onChange={(e) => setDraftTo(e.target.value)}
                          style={{ maxWidth: 220 }}
                        />
                        <button
                          type="button"
                          className="btn btn--primary"
                          disabled={!draftValid || isBusy}
                          onClick={() => void handleSaveDates(item)}
                        >
                          Save
                        </button>
                      </div>
                    )}

                    {availableExtras.length > 0 && (
                      <ul className="item__extras">
                        {availableExtras.map((opt) => {
                          const selected = item.extraOptions.find((e) => e.extraOptionId === opt.id)
                          return (
                            <li key={opt.id}>
                              <label className="check">
                                <input
                                  type="checkbox"
                                  checked={Boolean(selected)}
                                  disabled={isBusy}
                                  onChange={() => void handleToggleExtra(item, opt.id)}
                                />{' '}
                                {opt.name}{' '}
                                <span className="price">
                                  {selected
                                    ? formatLei(selected.totalPrice)
                                    : `${opt.price} lei ${opt.pricingType === 'PerDay' ? 'a day' : 'once'}`}
                                </span>
                              </label>
                            </li>
                          )
                        })}
                      </ul>
                    )}

                    <div className="item__foot">
                      <span>
                        <button
                          className="btn btn--quiet"
                          type="button"
                          disabled={isBusy}
                          onClick={() => {
                            if (isEditing) {
                              setEditingItemId(null)
                            } else {
                              setDraftFrom(toDateTimeLocalValue(item.startDate))
                              setDraftTo(toDateTimeLocalValue(item.endDate))
                              setEditingItemId(item.id)
                            }
                          }}
                        >
                          {isEditing ? 'Cancel' : 'Change dates'}
                        </button>{' '}
                        <button
                          className="btn btn--quiet"
                          type="button"
                          disabled={isBusy}
                          onClick={() => void handleRemove(item.id)}
                        >
                          Remove
                        </button>
                      </span>
                      <span>
                        <span className="muted">
                          {formatDays(item.rentalDays)} × {item.dailyRate} lei
                          {item.extraOptions.length > 0 ? ' + extras' : ''}
                        </span>{' '}
                        &nbsp;<b className="num">{formatLei(item.lineTotal)}</b>
                      </span>
                    </div>
                  </div>
                </article>
              )
            })}

            {items.length < maxItems && (
              <div className="empty-hook">
                <span>
                  {items.length === 0 ? (
                    <>
                      <b>Your cart is empty.</b> <span className="muted">Pick a car and its key hangs here.</span>
                    </>
                  ) : (
                    <>
                      <b>{hooksLeft === 1 ? 'One hook left.' : `${hooksLeft} hooks left.`}</b>{' '}
                      <span className="muted">You can add up to {maxItems} cars to one order.</span>
                    </>
                  )}
                </span>
                <Link className="btn" to="/catalog">
                  {items.length === 0 ? 'Browse cars' : 'Add another car'}
                </Link>
              </div>
            )}
          </div>

          <aside className="sum slip" aria-label="Order summary">
            <div className="perf" aria-hidden="true" />
            <div className="sum__in">
              <h2>Summary</h2>
              <dl className="lines">
                {items.map((item) => (
                  <div key={item.id}>
                    <dt>
                      {item.brandName} {item.modelName}, {item.licensePlate}
                    </dt>
                    <dd>{formatLei(item.lineTotal)}</dd>
                  </div>
                ))}
                <div>
                  <dt>Pick-up place</dt>
                  <dd className="muted">chosen at checkout</dd>
                </div>
                <div className="total">
                  <dt>Total so far</dt>
                  <dd>{formatLei(cart?.subtotal ?? 0)}</dd>
                </div>
              </dl>

              <p style={{ margin: '18px 0 0' }}>
                {items.length > 0 && (cart?.allAvailable ?? false) ? (
                  <Link className="btn btn--primary btn--block" to="/checkout">
                    Go to checkout
                  </Link>
                ) : (
                  <button type="button" className="btn btn--primary btn--block" disabled>
                    Go to checkout
                  </button>
                )}
              </p>

              {items.length > 0 && (
                <>
                  <hr />
                  <p style={{ margin: 0 }}>
                    <span className={`stamp ${cart?.allAvailable ? 'stamp--ok' : 'stamp--no'}`}>
                      {cart?.allAvailable
                        ? items.length === 1
                          ? 'This car is free'
                          : 'All cars are free'
                        : 'Update unavailable car'}
                    </span>
                  </p>
                </>
              )}
              <p className="fine">
                Checked on the server. We re-verify prices and availability at checkout, and a car is held only when
                payment begins.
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
