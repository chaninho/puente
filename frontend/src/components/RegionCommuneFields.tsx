import { useQuery } from '@tanstack/react-query'
import { useEffect, useMemo, useState } from 'react'
import { api } from '@/lib/api'
import type { CommuneOption } from '@/lib/types'
import { Field, Select } from '@/components/ui'

export function RegionCommuneFields({
  communes,
  communeId,
  onCommuneChange,
  emptyLabel = 'Prefiero no indicar',
}: {
  communes: CommuneOption[] | undefined
  communeId: string
  onCommuneChange: (communeId: string) => void
  emptyLabel?: string
}) {
  const [region, setRegion] = useState('')
  const regions = useQuery({
    queryKey: ['catalogs', 'regiones'],
    queryFn: async () => (await api.get<string[]>('/catalogs/regiones')).data,
  })

  useEffect(() => {
    const selected = communes?.find((commune) => commune.id === communeId)
    if (selected) setRegion(selected.region)
  }, [communeId, communes])

  const availableRegions = useMemo(() => {
    const regionsWithCommunes = new Set((communes ?? []).map((commune) => commune.region))
    return (regions.data ?? []).filter((name) => regionsWithCommunes.has(name))
  }, [communes, regions.data])

  const availableCommunes = (communes ?? []).filter((commune) => commune.region === region)

  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <Field label="Región" htmlFor="region">
        <Select
          id="region"
          value={region}
          onChange={(event) => {
            setRegion(event.target.value)
            onCommuneChange('')
          }}
        >
          <option value="">Selecciona una región</option>
          {availableRegions.map((name) => (
            <option key={name} value={name}>
              {name}
            </option>
          ))}
        </Select>
      </Field>
      <Field label="Comuna" htmlFor="communeId">
        <Select
          id="communeId"
          value={communeId}
          disabled={!region}
          onChange={(event) => onCommuneChange(event.target.value)}
        >
          <option value="">{region ? emptyLabel : 'Selecciona una región primero'}</option>
          {availableCommunes.map((commune) => (
            <option key={commune.id} value={commune.id}>
              {commune.name}
            </option>
          ))}
        </Select>
      </Field>
    </div>
  )
}
