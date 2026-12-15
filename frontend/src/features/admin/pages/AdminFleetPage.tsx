import { useEffect, useState, type FormEvent } from 'react'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Spinner } from '../../../components/Spinner'
import { Switch } from '../../../components/Switch'
import { ApiError } from '../../../lib/http'
import { formatLei } from '../../cart/utils/format'
import { adminFleetApi } from '../api/adminFleetApi'
import { CarEditorPanel } from '../components/CarEditorPanel'
import { ModelEditorPanel } from '../components/ModelEditorPanel'
import type {
  AdminCar,
  AdminCarBrand,
  AdminCarModel,
  AdminCarModelImage,
  AdminCarStatus,
  AdminExtraOption,
  FeatureDefinitionOption,
} from '../types'

type FleetTab = 'cars' | 'models' | 'extras'

type EditorState =
  | { kind: 'none' }
  | { kind: 'create-model' }
  | { kind: 'edit-model'; model: AdminCarModel }
  | { kind: 'create-car' }
  | { kind: 'edit-car'; car: AdminCar }

export function AdminFleetPage() {
  const [tab, setTab] = useState<FleetTab>('cars')
  const [search, setSearch] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

  const [brands, setBrands] = useState<AdminCarBrand[]>([])
  const [featureDefs, setFeatureDefs] = useState<FeatureDefinitionOption[]>([])
  const [models, setModels] = useState<AdminCarModel[]>([])
  const [cars, setCars] = useState<AdminCar[]>([])
  const [extras, setExtras] = useState<AdminExtraOption[]>([])

  const [editor, setEditor] = useState<EditorState>({ kind: 'none' })
  const [savingId, setSavingId] = useState<number | null>(null)

  // Quick inline ExtraOption form
  const [newExtraName, setNewExtraName] = useState('')
  const [newExtraPrice, setNewExtraPrice] = useState('20')
  const [newExtraType, setNewExtraType] = useState<'PerDay' | 'Fixed'>('PerDay')
  const [creatingExtra, setCreatingExtra] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      adminFleetApi.listBrands(controller.signal),
      adminFleetApi.listFeatureDefinitions(controller.signal),
      adminFleetApi.listModels(controller.signal),
      adminFleetApi.listCars(controller.signal),
      adminFleetApi.listExtraOptions(controller.signal),
    ])
      .then(([b, defs, m, c, e]) => {
        setBrands(b)
        setFeatureDefs(defs)
        setModels(m)
        setCars(c)
        setExtras(e)
        setError(null)
        setLoading(false)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setError(err instanceof ApiError ? err.message : 'Could not load fleet data.')
        setLoading(false)
      })

    return () => controller.abort()
  }, [])

  const q = search.trim().toLowerCase()
  const filteredCars = cars.filter(
    (c) =>
      !q ||
      c.licensePlate.toLowerCase().includes(q) ||
      `${c.brandName} ${c.modelName}`.toLowerCase().includes(q) ||
      c.vin.toLowerCase().includes(q),
  )
  const filteredModels = models.filter(
    (m) => !q || m.brandName.toLowerCase().includes(q) || m.name.toLowerCase().includes(q),
  )
  const filteredExtras = extras.filter((e) => !q || e.name.toLowerCase().includes(q))

  async function handleQuickCarStatus(car: AdminCar, status: AdminCarStatus) {
    setSavingId(car.id)
    setActionError(null)
    try {
      const updated = await adminFleetApi.updateCarStatus(car.id, status)
      setCars((prev) => prev.map((c) => (c.id === updated.id ? updated : c)))
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not update car status.')
    } finally {
      setSavingId(null)
    }
  }

  async function handleToggleModelActive(model: AdminCarModel) {
    setSavingId(model.id)
    setActionError(null)
    try {
      const updated = await adminFleetApi.setModelActive(model.id, !model.isActive)
      setModels((prev) => prev.map((m) => (m.id === updated.id ? updated : m)))
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not update model visibility.')
    } finally {
      setSavingId(null)
    }
  }

  function handleModelSaved(saved: AdminCarModel) {
    setModels((prev) => {
      const exists = prev.some((m) => m.id === saved.id)
      return exists ? prev.map((m) => (m.id === saved.id ? saved : m)) : [saved, ...prev]
    })
    setEditor({ kind: 'none' })
  }

  function handleModelImagesChanged(modelId: number, nextImages: AdminCarModelImage[]) {
    setModels((prev) => prev.map((m) => (m.id === modelId ? { ...m, images: nextImages } : m)))
  }

  function handleCarSaved(saved: AdminCar) {
    setCars((prev) => {
      const exists = prev.some((c) => c.id === saved.id)
      if (!exists) {
        setModels((ms) => ms.map((m) => (m.id === saved.carModelId ? { ...m, carCount: m.carCount + 1 } : m)))
      }
      return exists ? prev.map((c) => (c.id === saved.id ? saved : c)) : [saved, ...prev]
    })
    setEditor({ kind: 'none' })
  }

  function handleMaintenanceCountChanged(carId: number, upcomingCount: number) {
    setCars((prev) => prev.map((c) => (c.id === carId ? { ...c, upcomingMaintenanceCount: upcomingCount } : c)))
  }

  async function handleCreateExtra(e: FormEvent) {
    e.preventDefault()
    if (!newExtraName.trim()) return
    setCreatingExtra(true)
    setActionError(null)
    try {
      const created = await adminFleetApi.createExtraOption({
        name: newExtraName.trim(),
        price: Number(newExtraPrice) || 0,
        pricingType: newExtraType,
        isActive: true,
      })
      setExtras((prev) => [...prev, created])
      setNewExtraName('')
      setNewExtraPrice('20')
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not add extra option.')
    } finally {
      setCreatingExtra(false)
    }
  }

  async function handleToggleExtraActive(extra: AdminExtraOption) {
    setSavingId(extra.id)
    setActionError(null)
    try {
      const updated = await adminFleetApi.updateExtraOption(extra.id, {
        name: extra.name,
        price: extra.price,
        pricingType: extra.pricingType,
        isActive: !extra.isActive,
      })
      setExtras((prev) => prev.map((e) => (e.id === updated.id ? updated : e)))
    } catch (err: unknown) {
      setActionError(err instanceof ApiError ? err.message : 'Could not update extra option.')
    } finally {
      setSavingId(null)
    }
  }

  if (loading) {
    return (
      <div className="page">
        <div className="wrap">
          <Spinner label="Loading fleet…" />
        </div>
      </div>
    )
  }

  return (
    <div className="page">
      <div className="wrap">
        <div className="row row--between">
          <h1>Fleet</h1>
          <span className="row">
            <button
              className="btn"
              type="button"
              onClick={() => {
                setTab('models')
                setEditor({ kind: 'create-model' })
              }}
            >
              Add a model
            </button>
            <button
              className="btn btn--primary"
              type="button"
              disabled={models.length === 0}
              onClick={() => {
                setTab('cars')
                setEditor({ kind: 'create-car' })
              }}
            >
              Add a car
            </button>
          </span>
        </div>

        {error && (
          <div style={{ marginTop: 16 }}>
            <Alert>{error}</Alert>
          </div>
        )}
        {actionError && (
          <div style={{ marginTop: 16 }}>
            <Alert>{actionError}</Alert>
          </div>
        )}

        <div className="row row--between" style={{ margin: '20px 0' }}>
          <div className="tabs">
            <button type="button" aria-pressed={tab === 'cars'} onClick={() => setTab('cars')}>
              Cars ({cars.length})
            </button>
            <button type="button" aria-pressed={tab === 'models'} onClick={() => setTab('models')}>
              Models ({models.length})
            </button>
            <button type="button" aria-pressed={tab === 'extras'} onClick={() => setTab('extras')}>
              Extras ({extras.length})
            </button>
          </div>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder={tab === 'extras' ? 'Search extras' : 'Plate, model or VIN'}
            aria-label="Search the fleet"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        {(editor.kind === 'create-model' || editor.kind === 'edit-model') && (
          <ModelEditorPanel
            key={editor.kind === 'edit-model' ? `model-${editor.model.id}` : 'model-new'}
            model={editor.kind === 'edit-model' ? editor.model : null}
            brands={brands}
            featureDefinitions={featureDefs}
            onBrandCreated={(brand) => setBrands((prev) => [...prev, brand].sort((a, b) => a.name.localeCompare(b.name)))}
            onSaved={handleModelSaved}
            onImagesChanged={handleModelImagesChanged}
            onClose={() => setEditor({ kind: 'none' })}
          />
        )}

        {(editor.kind === 'create-car' || editor.kind === 'edit-car') && (
          <CarEditorPanel
            key={editor.kind === 'edit-car' ? `car-${editor.car.id}` : 'car-new'}
            car={editor.kind === 'edit-car' ? editor.car : null}
            models={models}
            onSaved={handleCarSaved}
            onMaintenanceCountChanged={handleMaintenanceCountChanged}
            onClose={() => setEditor({ kind: 'none' })}
          />
        )}

        {tab === 'cars' && (
          <div className="slip tablewrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Plate</th>
                  <th>Model</th>
                  <th>VIN</th>
                  <th>Fitted</th>
                  <th className="r">Per day</th>
                  <th>Status</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {filteredCars.map((car) => (
                  <tr key={car.id}>
                    <td>
                      <KeyTag label={car.licensePlate} size="sm" />
                    </td>
                    <td>
                      {car.brandName} {car.modelName} {car.modelYear}
                      {car.upcomingMaintenanceCount > 0 && (
                        <div className="fine" style={{ margin: 0 }}>
                          {car.upcomingMaintenanceCount} scheduled maintenance
                        </div>
                      )}
                    </td>
                    <td className="muted">{car.vin}</td>
                    <td>{car.features.map((f) => f.name).join(', ') || 'Base'}</td>
                    <td className="r">{formatLei(car.dailyRate)}</td>
                    <td>
                      <select
                        className="select"
                        aria-label={`Status of ${car.licensePlate}`}
                        value={car.status}
                        disabled={savingId === car.id}
                        onChange={(e) => void handleQuickCarStatus(car, e.target.value as AdminCarStatus)}
                      >
                        <option value="Available">Available</option>
                        <option value="InMaintenance">In maintenance</option>
                        <option value="Retired">Retired</option>
                      </select>
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn--quiet"
                        onClick={() => setEditor({ kind: 'edit-car', car })}
                      >
                        Edit
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'models' && (
          <div className="slip tablewrap">
            <table className="table">
              <thead>
                <tr>
                  <th>Brand</th>
                  <th>Model</th>
                  <th>Year</th>
                  <th>Seats</th>
                  <th className="r">Base per day</th>
                  <th className="r">Cars</th>
                  <th className="r">Photos</th>
                  <th>In the shop</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {filteredModels.map((model) => (
                  <tr key={model.id}>
                    <td>{model.brandName}</td>
                    <td>
                      <b>{model.name}</b>
                    </td>
                    <td>{model.modelYear}</td>
                    <td>{model.seats}</td>
                    <td className="r">{formatLei(model.basePricePerDay)}</td>
                    <td className="r">{model.carCount}</td>
                    <td className="r">{model.images.length}</td>
                    <td>
                      <Switch
                        label={`${model.name} is shown in the shop`}
                        checked={model.isActive}
                        disabled={savingId === model.id}
                        onChange={() => void handleToggleModelActive(model)}
                      />
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn--quiet"
                        onClick={() => setEditor({ kind: 'edit-model', model })}
                      >
                        Edit &amp; photos
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'extras' && (
          <div className="stack">
            <div className="slip slip--pad">
              <h3 style={{ margin: '0 0 12px' }}>Add a rental extra</h3>
              <form onSubmit={(e) => void handleCreateExtra(e)} className="row" style={{ flexWrap: 'wrap', gap: 10 }}>
                <input
                  className="input"
                  style={{ flex: '2 1 200px' }}
                  type="text"
                  placeholder="Extra name (e.g. Snow chains)"
                  aria-label="New extra name"
                  required
                  value={newExtraName}
                  onChange={(e) => setNewExtraName(e.target.value)}
                />
                <input
                  className="input"
                  style={{ width: 110 }}
                  type="number"
                  min={0}
                  step="1"
                  aria-label="New extra price"
                  required
                  value={newExtraPrice}
                  onChange={(e) => setNewExtraPrice(e.target.value)}
                />
                <select
                  className="select"
                  style={{ width: 130 }}
                  aria-label="New extra pricing type"
                  value={newExtraType}
                  onChange={(e) => setNewExtraType(e.target.value as 'PerDay' | 'Fixed')}
                >
                  <option value="PerDay">Per day</option>
                  <option value="Fixed">Fixed</option>
                </select>
                <button type="submit" className="btn btn--primary" disabled={creatingExtra}>
                  {creatingExtra ? 'Adding…' : 'Add extra'}
                </button>
              </form>
            </div>

            <div className="slip tablewrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>Name</th>
                    <th>Pricing</th>
                    <th className="r">Price</th>
                    <th>Active</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredExtras.map((extra) => (
                    <tr key={extra.id}>
                      <td>
                        <b>{extra.name}</b>
                      </td>
                      <td>{extra.pricingType === 'PerDay' ? 'Per day' : 'Fixed per rental'}</td>
                      <td className="r">{formatLei(extra.price)}</td>
                      <td>
                        <Switch
                          label={`${extra.name} is active`}
                          checked={extra.isActive}
                          disabled={savingId === extra.id}
                          onChange={() => void handleToggleExtraActive(extra)}
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {((tab === 'cars' && filteredCars.length === 0) ||
          (tab === 'models' && filteredModels.length === 0) ||
          (tab === 'extras' && filteredExtras.length === 0)) && (
          <div className="slip slip--pad" style={{ marginTop: 16 }}>
            <h3>No fleet item matches</h3>
            <p className="muted" style={{ margin: '6px 0 0' }}>
              Try clearing your search box.
            </p>
          </div>
        )}

        <p className="fine">
          A car&apos;s daily price is its model&apos;s base price plus what is fitted to it. Retired cars stay in past
          orders but can no longer be rented.
        </p>
      </div>
    </div>
  )
}
