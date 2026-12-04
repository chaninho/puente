import { Check, Search } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Input } from '@/components/ui'
import { cn } from '@/lib/cn'
import type { NamedItem } from '@/lib/types'

function normalize(value: string) {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .trim()
}

export function SkillPicker({
  items,
  selected,
  onToggle,
  placeholder = 'Buscar habilidad…',
  className,
}: {
  items: NamedItem[]
  selected: string[]
  onToggle: (id: string) => void
  placeholder?: string
  className?: string
}) {
  const [query, setQuery] = useState('')
  const term = normalize(query)

  const visible = useMemo(() => {
    if (!term) return items
    return items.filter(
      (item) => selected.includes(item.id) || normalize(item.name).includes(term),
    )
  }, [items, selected, term])

  return (
    <div className={cn('space-y-3', className)}>
      <div className="relative">
        <Search className="pointer-events-none absolute left-4 top-1/2 h-4 w-4 -translate-y-1/2 text-muted" />
        <Input
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          placeholder={placeholder}
          className="pl-11"
          aria-label="Buscar habilidad"
        />
      </div>

      {visible.length > 0 ? (
        <div className="flex flex-wrap gap-2">
          {visible.map((item) => {
            const active = selected.includes(item.id)

            return (
              <button
                key={item.id}
                type="button"
                onClick={() => onToggle(item.id)}
                className={cn(
                  'inline-flex items-center gap-1.5 rounded-full border px-3 py-1.5 text-xs font-semibold transition',
                  active
                    ? 'border-primary bg-primary text-white'
                    : 'border-line bg-surface text-ink-soft hover:border-primary/40',
                )}
              >
                {active && <Check className="h-3 w-3" />}
                {item.name}
              </button>
            )
          })}
        </div>
      ) : (
        <p className="text-xs text-muted">No encontramos habilidades con ese nombre.</p>
      )}
    </div>
  )
}
