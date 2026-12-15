import { useEffect, useState, type FormEvent } from 'react'
import { Alert } from '../../../components/Alert'
import { ApiError } from '../../../lib/http'
import { formatLei, formatShortDateTime } from '../../cart/utils/format'
import { adminFleetApi } from '../api/adminFleetApi'
import type { AdminCar, AdminCarModel, AdminCarStatus, AdminMaintenanceBlock } from '../types'

interface CarEditorPanelProps {
  car: AdminCar | null
  models: AdminCarModel[]
  onSaved: (saved: AdminCar) => void
  onMaintenanceCountChanged: (carId: number, upcomingCount: number) => void
  onClose: () => void
}

export function CarEditorPanel({
  car,
  models,
  onSaved,
  onMaintenanceCountChanged,
  onClose,
}: CarEditorPanelProps) {
  const [carModelId, setCarModelId] = useState<number>(car?.carModelId ?? models[0]?.id ?? 0)
  const [licensePlate, setLicensePlate] = useState(car?.licensePlate ?? '')
  const [vin, setVin] = useState(car?.vin ?? '')
  const [status, setStatus] = useState<AdminCarStatus>(car?.status ?? 'Available')
  const [selectedFeatureIds, setSelectedFeatureIds] = useState<number[]>(() =>
    car ? car.features.map((f) => f.carFeatureId) : [],
  )

  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const [blocks, setBlocks] = useState<AdminMaintenanceBlock[]>([])
  const [loadingBlocks, setLoadingBlocks] = useState(Boolean(car))
  const [blockStart, setBlockStart] = useState('')
  const [blockEnd, setBlockEnd] = useState('')
  const [blockReason, setBlockReason] = useState('')
  const [blockError, setBlockError] = useState<string | null>(null)
  const [addingBlock, setAddingBlock] = useState(false)

  useEffect(() => {
    if (!car) return
    const controller = new AbortController()
    adminFleetApi
      .listMaintenanceBlocks(car.id, controller.signal)
      .then((list) => {
        setBlocks(list)
        setLoadingBlocks(false)
      })
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === 'AbortError') return
        setBlockError(err instanceof ApiError ? err.message : 'Could not load maintenance blocks.')
        setLoadingBlocks(false)
      })
    return () => controller.abort()
  }, [car])

  const selectedModel = models.find((m) => m.id === carModelId) ?? null

  function handleModelChange(nextModelId: number) {
    setCarModelId(nextModelId)
    setSelectedFeatureIds([])
  }

  function handleSelectExclusive(groupFeatureIds: number[], chosenId: number | null) {
    setSelectedFeatureIds((prev) => {
      const withoutGroup = prev.filter((id) => !groupFeatureIds.includes(id))
      return chosenId === null ? withoutGroup : [...withoutGroup, chosenId]
    })
  }

  function handleToggleNonExclusive(featureId: number) {
    setSelectedFeatureIds((prev) =>
      prev.includes(featureId) ? prev.filter((id) => id !== featureId) : [...prev, featureId],
    )
  }

  const calculatedRate = selectedModel
    ? selectedModel.basePricePerDay +
      selectedModel.features
        .filter((f) => selectedFeatureIds.includes(f.carFeatureId))
        .reduce((sum, f) => sum + f.extraPricePerDay, 0)
    : 0

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setError(null)
    try {
      const saved = car
        ? await adminFleetApi.updateCar(car.id, {
            vin: vin.trim(),
            licensePlate: licensePlate.trim(),
            status,
            isActive: status !== 'Retired',
            carFeatureIds: selectedFeatureIds,
          })
        : await adminFleetApi.createCar({
            carModelId,
            vin: vin.trim(),
            licensePlate: licensePlate.trim(),
            status,
            carFeatureIds: selectedFeatureIds,
          })
      onSaved(saved)
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Could not save car.')
    } finally {
      setSaving(false)
    }
  }

  async function handleAddMaintenance(e: FormEvent) {
    e.preventDefault()
    if (!car || !blockStart || !blockEnd) return
    setAddingBlock(true)
    setBlockError(null)
    try {
      const created = await adminFleetApi.createMaintenanceBlock(car.id, {
        startDate: new Date(blockStart).toISOString(),
        endDate: new Date(blockEnd).toISOString(),
        reason: blockReason.trim() || null,
      })
      const nextBlocks = [created, ...blocks]
      setBlocks(nextBlocks)
      setBlockStart('')
      setBlockEnd('')
      setBlockReason('')
      const now = Date.now()
      onMaintenanceCountChanged(
        car.id,
        nextBlocks.filter((b) => Date.parse(b.endDate) > now).length,
      )
    } catch (err: unknown) {
      setBlockError(err instanceof ApiError ? err.message : 'Could not schedule maintenance.')
    } finally {
      setAddingBlock(false)
    }
  }

  async function handleDeleteMaintenance(blockId: number) {
    if (!car) return
    setBlockError(null)
    try {
      await adminFleetApi.deleteMaintenanceBlock(car.id, blockId)
      const nextBlocks = blocks.filter((b) => b.id !== blockId)
      setBlocks(nextBlocks)
      const now = Date.now()
      onMaintenanceCountChanged(
        car.id,
        nextBlocks.filter((b) => Date.parse(b.endDate) > now).length,
      )
    } catch (err: unknown) {
      setBlockError(err instanceof ApiError ? err.message : 'Could not delete maintenance block.')
    }
  }

  const featureGroups = (selectedModel?.features ?? []).reduce<
    Record<string, { uniquePerCar: boolean; items: AdminCarModel['features'] }>
  >((acc, f) => {
    const entry = acc[f.featureGroup] ?? { uniquePerCar: f.uniquePerCar, items: [] }
    entry.items.push(f)
    acc[f.featureGroup] = entry
    return acc
  }, {})

  return (
    <section className="slip slip--pad" style={{ marginBottom: 24 }} aria-label={car ? 'Edit car' : 'Add car'}>
      <div className="row row--between" style={{ marginBottom: 16 }}>
        <h2 style={{ margin: 0 }}>{car ? `Edit ${car.licensePlate}` : 'Add a physical car'}</h2>
        <button type="button" className="btn btn--quiet" onClick={onClose}>
          Close
        </button>
      </div>

      {error && (
        <div style={{ marginBottom: 16 }}>
          <Alert>{error}</Alert>
        </div>
      )}

      <form onSubmit={(e) => void handleSubmit(e)} className="stack">
        <div className="two">
          <div>
            <label className="label" htmlFor="car-model">
              Model
            </label>
            <select
              id="car-model"
              className="select"
              value={carModelId}
              disabled={Boolean(car)}
              onChange={(e) => handleModelChange(Number(e.target.value))}
              required
            >
              {models.map((m) => (
                <option key={m.id} value={m.id}>
                  {m.brandName} {m.name} {m.modelYear} ({formatLei(m.basePricePerDay)}/day)
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className="label" htmlFor="car-status">
              Status
            </label>
            <select
              id="car-status"
              className="select"
              value={status}
              onChange={(e) => setStatus(e.target.value as AdminCarStatus)}
            >
              <option value="Available">Available</option>
              <option value="InMaintenance">In maintenance</option>
              <option value="Retired">Retired</option>
            </select>
          </div>
        </div>

        <div className="two">
          <div>
            <label className="label" htmlFor="car-plate">
              License plate
            </label>
            <input
              id="car-plate"
              className="input"
              type="text"
              placeholder="DJ-99-ARC"
              required
              value={licensePlate}
              onChange={(e) => setLicensePlate(e.target.value)}
            />
          </div>
          <div>
            <label className="label" htmlFor="car-vin">
              VIN
            </label>
            <input
              id="car-vin"
              className="input"
              type="text"
              placeholder="UU1LOGAN024000099"
              required
              value={vin}
              onChange={(e) => setVin(e.target.value)}
            />
          </div>
        </div>

        {selectedModel && (
          <div>
            <div className="row row--between" style={{ marginBottom: 8 }}>
              <span className="label" style={{ margin: 0 }}>
                Permanent fitted features
              </span>
              <b>Calculated daily rate: {formatLei(calculatedRate)} / day</b>
            </div>
            <div className="two">
              {Object.entries(featureGroups).map(([group, data]) => {
                const groupIds = data.items.map((i) => i.carFeatureId)
                return (
                  <div key={group} style={{ border: '1px solid var(--rule-soft)', padding: 12 }}>
                    <b style={{ display: 'block', marginBottom: 8 }}>
                      {group} {data.uniquePerCar ? '(choose one)' : ''}
                    </b>
                    <div className="stack" style={{ gap: 6 }}>
                      {data.items.map((item) => {
                        const checked = selectedFeatureIds.includes(item.carFeatureId)
                        return (
                          <label key={item.carFeatureId} className="row row--between" style={{ cursor: 'pointer', marginTop: 4 }}>
                            <span className="row">
                              <input
                                type={data.uniquePerCar ? 'radio' : 'checkbox'}
                                name={data.uniquePerCar ? `car-group-${group}` : undefined}
                                checked={checked}
                                onChange={() =>
                                  data.uniquePerCar
                                    ? handleSelectExclusive(groupIds, item.carFeatureId)
                                    : handleToggleNonExclusive(item.carFeatureId)
                                }
                              />
                              <span>{item.name}</span>
                            </span>
                            <span className="fine" style={{ margin: 0 }}>
                              {item.extraPricePerDay > 0 ? `+${formatLei(item.extraPricePerDay)}` : 'included'}
                            </span>
                          </label>
                        )
                      })}
                    </div>
                  </div>
                )
              })}
            </div>
          </div>
        )}

        <div className="row">
          <button type="submit" className="btn btn--primary" disabled={saving || !carModelId}>
            {saving ? 'Saving…' : car ? 'Save car changes' : 'Create car'}
          </button>
          <button type="button" className="btn btn--quiet" onClick={onClose}>
            Cancel
          </button>
        </div>
      </form>

      {car && (
        <div style={{ marginTop: 28, paddingTop: 20, borderTop: '1px solid var(--rule-soft)' }}>
          <h3 style={{ margin: '0 0 10px' }}>Maintenance schedule ({blocks.length})</h3>
          {blockError && (
            <div style={{ marginBottom: 12 }}>
              <Alert>{blockError}</Alert>
            </div>
          )}

          {loadingBlocks ? (
            <p className="muted">Loading maintenance blocks…</p>
          ) : blocks.length === 0 ? (
            <p className="muted">No maintenance windows scheduled for this car.</p>
          ) : (
            <div className="stack" style={{ marginBottom: 16 }}>
              {blocks.map((block) => (
                <div
                  key={block.id}
                  className="row row--between"
                  style={{ border: '1px solid var(--rule-soft)', padding: '8px 12px' }}
                >
                  <div>
                    <b>
                      {formatShortDateTime(block.startDate)} → {formatShortDateTime(block.endDate)}
                    </b>
                    {block.reason && (
                      <div className="fine" style={{ margin: 0 }}>
                        {block.reason}
                      </div>
                    )}
                  </div>
                  <button
                    type="button"
                    className="btn btn--quiet"
                    onClick={() => void handleDeleteMaintenance(block.id)}
                  >
                    Remove
                  </button>
                </div>
              ))}
            </div>
          )}

          <form onSubmit={(e) => void handleAddMaintenance(e)} className="row" style={{ flexWrap: 'wrap', gap: 10 }}>
            <input
              className="input"
              style={{ flex: '1 1 180px' }}
              type="datetime-local"
              aria-label="Maintenance start"
              required
              value={blockStart}
              onChange={(e) => setBlockStart(e.target.value)}
            />
            <input
              className="input"
              style={{ flex: '1 1 180px' }}
              type="datetime-local"
              aria-label="Maintenance end"
              required
              value={blockEnd}
              onChange={(e) => setBlockEnd(e.target.value)}
            />
            <input
              className="input"
              style={{ flex: '2 1 200px' }}
              type="text"
              placeholder="Reason (e.g. 60,000 km service)"
              aria-label="Maintenance reason"
              value={blockReason}
              onChange={(e) => setBlockReason(e.target.value)}
            />
            <button type="submit" className="btn" disabled={addingBlock}>
              {addingBlock ? 'Scheduling…' : 'Schedule maintenance'}
            </button>
          </form>
        </div>
      )}
    </section>
  )
}
