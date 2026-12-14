import { useState } from 'react'
import { Alert } from '../../../components/Alert'
import { KeyTag } from '../../../components/KeyTag'
import { Switch } from '../../../components/Switch'
import type { AdminFleetCarStatus } from '../../../data/mockData'
import { useMockStore } from '../../../lib/useMockStore'

type FleetTab = 'cars' | 'models'

export function AdminFleetPage() {
  const { fleetCars, updateFleetCarStatus, fleetModels, toggleFleetModelInShop } = useMockStore()
  const [tab, setTab] = useState<FleetTab>('cars')
  const [search, setSearch] = useState('')
  const [actionNotice, setActionNotice] = useState<string | null>(null)

  const q = search.trim().toLowerCase()
  const filteredCars = fleetCars.filter(
    (c) =>
      !q ||
      c.plate.toLowerCase().includes(q) ||
      c.model.toLowerCase().includes(q) ||
      c.vin.toLowerCase().includes(q),
  )
  const filteredModels = fleetModels.filter(
    (m) => !q || m.brand.toLowerCase().includes(q) || m.name.toLowerCase().includes(q),
  )

  return (
    <div className="page">
      <div className="wrap">
        <div className="row row--between">
          <h1>Fleet</h1>
          <span className="row">
            <button
              className="btn"
              type="button"
              onClick={() => setActionNotice('Adding and editing models will connect to the admin fleet API in Phase II.')}
            >
              Add a model
            </button>
            <button
              className="btn btn--primary"
              type="button"
              onClick={() => setActionNotice('Adding and editing cars will connect to the admin fleet API in Phase II.')}
            >
              Add a car
            </button>
          </span>
        </div>

        {actionNotice && (
          <div style={{ marginTop: 16 }}>
            <Alert tone="info">{actionNotice}</Alert>
          </div>
        )}

        <div className="row row--between" style={{ margin: '20px 0' }}>
          <div className="tabs">
            <button type="button" aria-pressed={tab === 'cars'} onClick={() => setTab('cars')}>
              Cars ({fleetCars.length})
            </button>
            <button type="button" aria-pressed={tab === 'models'} onClick={() => setTab('models')}>
              Models ({fleetModels.length})
            </button>
          </div>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            type="search"
            placeholder="Plate, model or VIN"
            aria-label="Search the fleet"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>

        <div className="slip tablewrap">
          {tab === 'cars' ? (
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
                  <tr key={car.plate}>
                    <td>
                      <KeyTag label={car.plate} size="sm" />
                    </td>
                    <td>{car.model}</td>
                    <td className="muted">{car.vin}</td>
                    <td>{car.fitted}</td>
                    <td className="r">{car.perDay} lei</td>
                    <td>
                      <select
                        className="select"
                        aria-label={`Status of ${car.plate}`}
                        value={car.status}
                        onChange={(e) => updateFleetCarStatus(car.plate, e.target.value as AdminFleetCarStatus)}
                      >
                        <option value="Available">Available</option>
                        <option value="In maintenance">In maintenance</option>
                        <option value="Retired">Retired</option>
                      </select>
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn--quiet"
                        onClick={() => setActionNotice(`Editing ${car.plate} will connect to the admin fleet API.`)}
                      >
                        Edit
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          ) : (
            <table className="table">
              <thead>
                <tr>
                  <th>Brand</th>
                  <th>Model</th>
                  <th>Year</th>
                  <th>Seats</th>
                  <th className="r">Base per day</th>
                  <th className="r">Cars</th>
                  <th>In the shop</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {filteredModels.map((model) => (
                  <tr key={`${model.brand}-${model.name}`}>
                    <td>{model.brand}</td>
                    <td>
                      <b>{model.name}</b>
                    </td>
                    <td>{model.year}</td>
                    <td>{model.seats}</td>
                    <td className="r">{model.basePerDay} lei</td>
                    <td className="r">{model.cars}</td>
                    <td>
                      <Switch
                        label={`${model.name} is shown in the shop`}
                        checked={model.inShop}
                        onChange={() => toggleFleetModelInShop(model.name)}
                      />
                    </td>
                    <td>
                      <button
                        type="button"
                        className="btn btn--quiet"
                        onClick={() => setActionNotice(`Editing ${model.name} will connect to the admin catalog API.`)}
                      >
                        Edit
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        {(tab === 'cars' ? filteredCars.length : filteredModels.length) === 0 && (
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
