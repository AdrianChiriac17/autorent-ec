import type { FeatureDefinition, FeatureGroupName } from '../../catalog/types'

const GROUPS: ReadonlyArray<{ group: FeatureGroupName; label: string }> = [
  { group: 'Engine', label: 'Engine' },
  { group: 'Transmission', label: 'Gearbox' },
  { group: 'Comfort', label: 'Comfort' },
  { group: 'Assistance', label: 'Driver assistance' },
]

type Props = {
  definitions: FeatureDefinition[]
  selectedIds: number[]
  availableDefinitionIds?: ReadonlySet<number>
  onChange: (nextIds: number[]) => void
}

export function FeatureFilterSidebar({ definitions, selectedIds, availableDefinitionIds, onChange }: Props) {
  const visibleDefinitions = availableDefinitionIds
    ? definitions.filter((d) => availableDefinitionIds.has(d.id) || selectedIds.includes(d.id))
    : definitions

  function setExclusive(group: FeatureGroupName, chosenId: number | null) {
    const groupIds = new Set(definitions.filter((d) => d.featureGroup === group).map((d) => d.id))
    const next = selectedIds.filter((id) => !groupIds.has(id))
    if (chosenId !== null) next.push(chosenId)
    onChange(next)
  }

  function toggleMulti(id: number) {
    if (selectedIds.includes(id)) {
      onChange(selectedIds.filter((x) => x !== id))
    } else {
      onChange([...selectedIds, id])
    }
  }

  return (
    <aside aria-label="Filter physical cars by equipment" className="filters slip">
      <div className="row row--between" style={{ paddingTop: 12 }}>
        <h3 style={{ margin: 0 }}>Equipment</h3>
        {selectedIds.length > 0 && (
          <button type="button" className="btn btn--quiet" onClick={() => onChange([])}>
            Clear
          </button>
        )}
      </div>

      {GROUPS.map(({ group, label }) => {
        const items = visibleDefinitions.filter((d) => d.featureGroup === group)
        if (items.length === 0) return null
        const isExclusive = items[0]?.uniquePerCar ?? false
        const selectedInGroup = items.find((d) => selectedIds.includes(d.id))?.id ?? null

        return (
          <fieldset key={group}>
            <legend>{label}</legend>
            {isExclusive ? (
              <>
                <label className="check">
                  <input
                    type="radio"
                    name={`model-feature-${group}`}
                    checked={selectedInGroup === null}
                    onChange={() => setExclusive(group, null)}
                  />{' '}
                  Any
                </label>
                {items.map((item) => (
                  <label key={item.id} className="check">
                    <input
                      type="radio"
                      name={`model-feature-${group}`}
                      checked={selectedInGroup === item.id}
                      onChange={() => setExclusive(group, item.id)}
                    />{' '}
                    {item.name}
                  </label>
                ))}
              </>
            ) : (
              items.map((item) => (
                <label key={item.id} className="check">
                  <input
                    type="checkbox"
                    checked={selectedIds.includes(item.id)}
                    onChange={() => toggleMulti(item.id)}
                  />{' '}
                  {item.name}
                </label>
              ))
            )}
          </fieldset>
        )
      })}
    </aside>
  )
}
