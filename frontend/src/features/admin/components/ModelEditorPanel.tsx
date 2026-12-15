import { useState, type FormEvent } from 'react'
import { Alert } from '../../../components/Alert'
import { ApiError } from '../../../lib/http'
import { formatLei } from '../../cart/utils/format'
import { adminFleetApi } from '../api/adminFleetApi'
import type {
  AdminCarBrand,
  AdminCarModel,
  AdminCarModelImage,
  FeatureDefinitionOption,
} from '../types'

interface ModelEditorPanelProps {
  model: AdminCarModel | null
  brands: AdminCarBrand[]
  featureDefinitions: FeatureDefinitionOption[]
  onBrandCreated: (brand: AdminCarBrand) => void
  onSaved: (saved: AdminCarModel) => void
  onImagesChanged: (modelId: number, images: AdminCarModelImage[]) => void
  onClose: () => void
}

export function ModelEditorPanel({
  model,
  brands,
  featureDefinitions,
  onBrandCreated,
  onSaved,
  onImagesChanged,
  onClose,
}: ModelEditorPanelProps) {
  const [carBrandId, setCarBrandId] = useState<number>(model?.carBrandId ?? brands[0]?.id ?? 0)
  const [newBrandName, setNewBrandName] = useState('')
  const [creatingBrand, setCreatingBrand] = useState(false)

  const [name, setName] = useState(model?.name ?? '')
  const [modelYear, setModelYear] = useState(() => String(model?.modelYear ?? new Date().getFullYear()))
  const [seats, setSeats] = useState(String(model?.seats ?? 5))
  const [basePricePerDay, setBasePricePerDay] = useState(String(model?.basePricePerDay ?? 160))
  const [description, setDescription] = useState(model?.description ?? '')
  const [isActive, setIsActive] = useState(model?.isActive ?? true)

  // Map of featureDefinitionId -> price string for selected features on this model
  const [selectedFeatures, setSelectedFeatures] = useState<Record<number, string>>(() => {
    const initial: Record<number, string> = {}
    if (model) {
      for (const f of model.features) {
        initial[f.featureDefinitionId] = String(f.extraPricePerDay)
      }
    }
    return initial
  })

  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const [images, setImages] = useState<AdminCarModelImage[]>(model?.images ?? [])
  const [uploadFile, setUploadFile] = useState<File | null>(null)
  const [uploadAsPrimary, setUploadAsPrimary] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [imageError, setImageError] = useState<string | null>(null)

  function toggleFeature(defId: number) {
    setSelectedFeatures((prev) => {
      const next = { ...prev }
      if (defId in next) {
        delete next[defId]
      } else {
        next[defId] = '0'
      }
      return next
    })
  }

  function setFeaturePrice(defId: number, value: string) {
    setSelectedFeatures((prev) => ({ ...prev, [defId]: value }))
  }

  async function handleCreateBrand() {
    const trimmed = newBrandName.trim()
    if (!trimmed) return
    setCreatingBrand(true)
    setError(null)
    try {
      const created = await adminFleetApi.createBrand(trimmed)
      onBrandCreated(created)
      setCarBrandId(created.id)
      setNewBrandName('')
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Could not create brand.')
    } finally {
      setCreatingBrand(false)
    }
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setSaving(true)
    setError(null)
    try {
      const features = Object.entries(selectedFeatures).map(([defId, priceStr]) => ({
        featureDefinitionId: Number(defId),
        extraPricePerDay: Math.max(0, Number(priceStr) || 0),
      }))
      const payload = {
        carBrandId,
        name: name.trim(),
        modelYear: Number(modelYear),
        seats: Number(seats),
        basePricePerDay: Number(basePricePerDay),
        description: description.trim() || null,
        isActive,
        features,
      }
      const saved = model
        ? await adminFleetApi.updateModel(model.id, payload)
        : await adminFleetApi.createModel(payload)
      onSaved(saved)
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Could not save car model.')
    } finally {
      setSaving(false)
    }
  }

  async function handleUploadImage() {
    if (!model || !uploadFile) return
    setUploading(true)
    setImageError(null)
    try {
      const created = await adminFleetApi.uploadModelImage(model.id, uploadFile, uploadAsPrimary)
      const nextImages = (created.isPrimary
        ? [created, ...images.map((img) => ({ ...img, isPrimary: false }))]
        : [...images, created]
      ).sort((a, b) => Number(b.isPrimary) - Number(a.isPrimary) || a.sortOrder - b.sortOrder)
      setImages(nextImages)
      onImagesChanged(model.id, nextImages)
      setUploadFile(null)
      setUploadAsPrimary(false)
    } catch (err: unknown) {
      setImageError(err instanceof ApiError ? err.message : 'Could not upload image.')
    } finally {
      setUploading(false)
    }
  }

  async function handleSetPrimary(imageId: number) {
    if (!model) return
    setImageError(null)
    try {
      const updated = await adminFleetApi.setPrimaryImage(model.id, imageId)
      setImages(updated)
      onImagesChanged(model.id, updated)
    } catch (err: unknown) {
      setImageError(err instanceof ApiError ? err.message : 'Could not update primary image.')
    }
  }

  async function handleDeleteImage(imageId: number) {
    if (!model) return
    setImageError(null)
    try {
      await adminFleetApi.deleteModelImage(model.id, imageId)
      const remaining = images.filter((i) => i.id !== imageId)
      if (remaining.length > 0 && !remaining.some((i) => i.isPrimary)) {
        remaining[0] = { ...remaining[0]!, isPrimary: true }
      }
      setImages(remaining)
      onImagesChanged(model.id, remaining)
    } catch (err: unknown) {
      setImageError(err instanceof ApiError ? err.message : 'Could not delete image.')
    }
  }

  const groupedDefs = featureDefinitions.reduce<Record<string, FeatureDefinitionOption[]>>((acc, def) => {
    const list = acc[def.featureGroup] ?? []
    list.push(def)
    acc[def.featureGroup] = list
    return acc
  }, {})

  return (
    <section className="slip slip--pad" style={{ marginBottom: 24 }} aria-label={model ? 'Edit model' : 'Add model'}>
      <div className="row row--between" style={{ marginBottom: 16 }}>
        <h2 style={{ margin: 0 }}>{model ? `Edit ${model.brandName} ${model.name}` : 'Add a car model'}</h2>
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
            <label className="label" htmlFor="model-brand">
              Brand
            </label>
            <select
              id="model-brand"
              className="select"
              value={carBrandId}
              onChange={(e) => setCarBrandId(Number(e.target.value))}
              required
            >
              {brands.map((b) => (
                <option key={b.id} value={b.id}>
                  {b.name}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label className="label" htmlFor="new-brand-name">
              Or add a new brand
            </label>
            <div className="row">
              <input
                id="new-brand-name"
                className="input"
                style={{ flex: '1 1 160px', minWidth: 0 }}
                type="text"
                placeholder="e.g. Hyundai"
                value={newBrandName}
                onChange={(e) => setNewBrandName(e.target.value)}
              />
              <button
                type="button"
                className="btn"
                disabled={creatingBrand || !newBrandName.trim()}
                onClick={() => void handleCreateBrand()}
              >
                {creatingBrand ? 'Adding…' : 'Add'}
              </button>
            </div>
          </div>
        </div>

        <div className="two">
          <div>
            <label className="label" htmlFor="model-name">
              Model name
            </label>
            <input
              id="model-name"
              className="input"
              type="text"
              required
              value={name}
              onChange={(e) => setName(e.target.value)}
            />
          </div>
          <div className="cols3">
            <div className="field" style={{ marginBottom: 0 }}>
              <label className="label" htmlFor="model-year">
                Year
              </label>
              <input
                id="model-year"
                className="input"
                type="number"
                min={1990}
                max={2035}
                required
                value={modelYear}
                onChange={(e) => setModelYear(e.target.value)}
              />
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label className="label" htmlFor="model-seats">
                Seats
              </label>
              <input
                id="model-seats"
                className="input"
                type="number"
                min={2}
                max={9}
                required
                value={seats}
                onChange={(e) => setSeats(e.target.value)}
              />
            </div>
            <div className="field" style={{ marginBottom: 0 }}>
              <label className="label" htmlFor="model-price">
                Base lei / day
              </label>
              <input
                id="model-price"
                className="input"
                type="number"
                min={1}
                step="0.01"
                required
                value={basePricePerDay}
                onChange={(e) => setBasePricePerDay(e.target.value)}
              />
            </div>
          </div>
        </div>

        <div>
          <label className="label" htmlFor="model-description">
            Description
          </label>
          <textarea
            id="model-description"
            className="input"
            rows={2}
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        </div>

        <label className="row" style={{ cursor: 'pointer' }}>
          <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} />
          <span>Shown in public catalog</span>
        </label>

        <div>
          <p className="label" style={{ marginBottom: 8 }}>
            Model-specific features &amp; daily surcharge (RON/day)
          </p>
          <div className="two">
            {Object.entries(groupedDefs).map(([group, defs]) => (
              <div key={group} style={{ border: '1px solid var(--rule-soft)', padding: 12 }}>
                <b style={{ display: 'block', marginBottom: 8 }}>{group}</b>
                <div className="stack" style={{ gap: 6 }}>
                  {defs.map((def) => {
                    const checked = def.id in selectedFeatures
                    return (
                      <div key={def.id} className="row row--between" style={{ marginTop: 6 }}>
                        <label className="row" style={{ cursor: 'pointer' }}>
                          <input type="checkbox" checked={checked} onChange={() => toggleFeature(def.id)} />
                          <span>{def.name}</span>
                        </label>
                        {checked && (
                          <input
                            className="input"
                            style={{ width: 92 }}
                            type="number"
                            min={0}
                            step="1"
                            aria-label={`${def.name} extra price per day`}
                            value={selectedFeatures[def.id] ?? '0'}
                            onChange={(e) => setFeaturePrice(def.id, e.target.value)}
                          />
                        )}
                      </div>
                    )
                  })}
                </div>
              </div>
            ))}
          </div>
        </div>

        <div className="row">
          <button type="submit" className="btn btn--primary" disabled={saving || !carBrandId}>
            {saving ? 'Saving…' : model ? 'Save model changes' : 'Create model'}
          </button>
          <button type="button" className="btn btn--quiet" onClick={onClose}>
            Cancel
          </button>
        </div>
      </form>

      {model && (
        <div style={{ marginTop: 28, paddingTop: 20, borderTop: '1px solid var(--rule-soft)' }}>
          <h3 style={{ margin: '0 0 10px' }}>Model photos ({images.length})</h3>
          <p className="fine" style={{ marginTop: 0 }}>
            JPEG, PNG or WebP up to 5 MB. Stored in Supabase Storage when configured (base price:{' '}
            {formatLei(model.basePricePerDay)}/day).
          </p>

          {imageError && (
            <div style={{ marginBottom: 12 }}>
              <Alert>{imageError}</Alert>
            </div>
          )}

          <div className="row" style={{ flexWrap: 'wrap', gap: 12, marginBottom: 16 }}>
            {images.map((img) => (
              <div
                key={img.id}
                style={{
                  border: img.isPrimary ? '2px solid var(--ink)' : '1px solid var(--rule-soft)',
                  padding: 8,
                  width: '100%',
                  maxWidth: 180,
                }}
              >
                <img
                  src={img.imageUrl}
                  alt={`${model.brandName} ${model.name}`}
                  style={{ width: '100%', height: 100, objectFit: 'cover', display: 'block', marginBottom: 8 }}
                />
                <div className="row row--between" style={{ gap: 6 }}>
                  {img.isPrimary ? (
                    <span className="fine" style={{ margin: 0, fontWeight: 700 }}>
                      Primary
                    </span>
                  ) : (
                    <button
                      type="button"
                      className="btn btn--quiet"
                      style={{ padding: '4px 8px', fontSize: '0.8rem' }}
                      onClick={() => void handleSetPrimary(img.id)}
                    >
                      Set primary
                    </button>
                  )}
                  <button
                    type="button"
                    className="btn btn--quiet"
                    style={{ padding: '4px 8px', fontSize: '0.8rem' }}
                    onClick={() => void handleDeleteImage(img.id)}
                  >
                    Delete
                  </button>
                </div>
              </div>
            ))}
            {images.length === 0 && <p className="muted">No photos uploaded for this model yet.</p>}
          </div>

          <div className="row" style={{ flexWrap: 'wrap', gap: 12 }}>
            <input
              type="file"
              accept="image/jpeg,image/png,image/webp"
              aria-label="Choose model image"
              style={{ maxWidth: '100%' }}
              onChange={(e) => setUploadFile(e.target.files?.[0] ?? null)}
            />
            <label className="row" style={{ cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={uploadAsPrimary}
                onChange={(e) => setUploadAsPrimary(e.target.checked)}
              />
              <span>Set as primary</span>
            </label>
            <button
              type="button"
              className="btn btn--primary"
              disabled={!uploadFile || uploading}
              onClick={() => void handleUploadImage()}
            >
              {uploading ? 'Uploading…' : 'Upload photo'}
            </button>
          </div>
        </div>
      )}
    </section>
  )
}
