import { useQuery } from '@tanstack/react-query'
import {
  Clock3,
  Filter,
  GraduationCap,
  MapPin,
  Plus,
  Search,
  SlidersHorizontal,
  Sparkles,
  X,
} from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '@/context/AuthContext'
import { api } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dayShort, offerTypeLabel } from '@/lib/format'
import type { CommuneOption, NamedItem, OfferListItem, OfferType, PagedResult } from '@/lib/types'
import {
  Button,
  Card,
  EmptyState,
  Field,
  Input,
  Pagination,
  SectionHeader,
  Select,
  Skeleton,
} from '@/components/ui'
import { OfferCard } from '@/components/domain'

interface Filters {
  query: string
  categoryId: string
  communeId: string
  type: string
  minAmount: string
  maxAmount: string
  days: string[]
  status: string
  sort: string
  matchCareer: boolean
  matchSkills: boolean
  matchSchedule: boolean
  matchRegion: boolean
}

const emptyFilters: Filters = {
  query: '',
  categoryId: '',
  communeId: '',
  type: '',
  minAmount: '',
  maxAmount: '',
  days: [],
  status: '',
  sort: 'recent',
  matchCareer: false,
  matchSkills: false,
  matchSchedule: false,
  matchRegion: false,
}

export function OffersPage() {
  const { user } = useAuth()
  const isAdmin = user?.role === 'Administrador'
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const [filters, setFilters] = useState<Filters>({
    ...emptyFilters,
    query: params.get('query') ?? '',
    categoryId: params.get('categoryId') ?? '',
    days: params.get('days')?.split(',').filter(Boolean) ?? [],
    status: params.get('status') ?? '',
    matchCareer: params.get('matchCareer') === 'true',
    matchSkills: params.get('matchSkills') === 'true',
    matchSchedule: params.get('matchSchedule') === 'true',
    matchRegion: params.get('matchRegion') === 'true',
  })
  const [page, setPage] = useState(1)
  const [showFilters, setShowFilters] = useState(false)

  const categories = useQuery({
    queryKey: ['catalogs', 'categorias'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/categorias')).data,
  })
  const communes = useQuery({
    queryKey: ['catalogs', 'comunas'],
    queryFn: async () => (await api.get<CommuneOption[]>('/catalogs/comunas')).data,
  })

  useEffect(() => {
    const next = new URLSearchParams()
    if (filters.query) next.set('query', filters.query)
    if (filters.categoryId) next.set('categoryId', filters.categoryId)
    if (filters.days.length) next.set('days', filters.days.join(','))
    if (isAdmin && filters.status) next.set('status', filters.status)
    if (filters.matchCareer) next.set('matchCareer', 'true')
    if (filters.matchSkills) next.set('matchSkills', 'true')
    if (filters.matchSchedule) next.set('matchSchedule', 'true')
    if (filters.matchRegion) next.set('matchRegion', 'true')
    setParams(next, { replace: true })
  }, [
    filters.query,
    filters.categoryId,
    filters.days,
    filters.status,
    isAdmin,
    filters.matchCareer,
    filters.matchSkills,
    filters.matchSchedule,
    filters.matchRegion,
    setParams,
  ])

  const queryParams = {
    query: filters.query || undefined,
    categoryId: filters.categoryId || undefined,
    communeId: filters.communeId || undefined,
    type: filters.type || undefined,
    minAmount: filters.minAmount || undefined,
    maxAmount: filters.maxAmount || undefined,
    days: filters.days.length ? filters.days.join(',') : undefined,
    matchCareer: filters.matchCareer || undefined,
    matchSkills: filters.matchSkills || undefined,
    matchSchedule: filters.matchSchedule || undefined,
    matchRegion: filters.matchRegion || undefined,
    sort: filters.sort || undefined,
    onlyOpen: isAdmin ? false : true,
    status: isAdmin && filters.status ? filters.status : undefined,
    page,
    pageSize: 12,
  }

  const offers = useQuery({
    queryKey: ['offers', queryParams],
    queryFn: async () => (await api.get<PagedResult<OfferListItem>>('/offers', { params: queryParams })).data,
  })

  const activeFilters = [
    filters.categoryId && 'Categoría',
    filters.communeId && 'Comuna',
    filters.type && 'Tipo',
    (filters.minAmount || filters.maxAmount) && 'Monto',
    filters.days.length > 0 && 'Días',
    filters.matchCareer && 'Mi carrera',
    filters.matchSkills && 'Mis habilidades',
    filters.matchSchedule && 'Mi horario',
    filters.matchRegion && 'Mi región',
    isAdmin && filters.status && 'Estado',
  ].filter(Boolean).length

  const clear = () => {
    setFilters(emptyFilters)
    setPage(1)
  }

  const set = (key: keyof Filters, value: string) => {
    setFilters((current) => ({ ...current, [key]: value }))
    setPage(1)
  }

  const toggleDay = (day: string) => {
    setFilters((current) => ({
      ...current,
      days: current.days.includes(day)
        ? current.days.filter((item) => item !== day)
        : [...current.days, day],
    }))
    setPage(1)
  }

  const toggleQuick = (key: 'matchCareer' | 'matchSkills' | 'matchSchedule' | 'matchRegion') => {
    setFilters((current) => ({ ...current, [key]: !current[key] }))
    setPage(1)
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Oportunidades"
        title={isAdmin ? 'Ofertas de la plataforma' : 'Encuentra tu próximo trabajo'}
        description={
          isAdmin
            ? 'Consulta ofertas abiertas y cerradas de todos los empleadores.'
            : 'Ofertas de empleadores registrados, con disponibilidad y pago claros desde el primer vistazo.'
        }
        action={
          user?.role === 'Empleador' ? (
            <Button onClick={() => navigate('/ofertas/nueva')}>
              <Plus className="h-4 w-4" /> Publicar oferta
            </Button>
          ) : undefined
        }
      />

      <Card className="p-4">
        <form
          onSubmit={(event) => {
            event.preventDefault()
            setPage(1)
            offers.refetch()
          }}
          className="flex flex-col gap-3 lg:flex-row"
        >
          <div className="flex flex-1 items-center gap-2 rounded-2xl border border-line bg-paper px-3">
            <Search className="h-4 w-4 shrink-0 text-muted" />
            <input
              value={filters.query}
              onChange={(event) => set('query', event.target.value)}
              placeholder="Busca por cargo, descripción o empleador…"
              className="h-11 w-full bg-transparent text-sm text-ink outline-none placeholder:text-muted/70"
            />
            {filters.query && (
              <button type="button" onClick={() => set('query', '')} className="text-muted hover:text-ink">
                <X className="h-4 w-4" />
              </button>
            )}
          </div>
          <div className="flex gap-2">
            <Button type="submit">Buscar</Button>
            <Button
              type="button"
              variant={activeFilters ? 'secondary' : 'outline'}
              onClick={() => setShowFilters((value) => !value)}
            >
              <SlidersHorizontal className="h-4 w-4" />
              Filtros {activeFilters ? `(${activeFilters})` : ''}
            </Button>
          </div>
        </form>

        {user?.role === 'Estudiante' && (
          <div className="mt-4 flex flex-wrap items-center gap-2 border-t border-line pt-4">
            <span className="mr-1 text-xs font-bold uppercase tracking-[0.14em] text-muted">Para ti</span>
            <QuickChip
              active={filters.matchCareer}
              icon={<GraduationCap className="h-3.5 w-3.5" />}
              label="Mi carrera"
              onClick={() => toggleQuick('matchCareer')}
            />
            <QuickChip
              active={filters.matchSkills}
              icon={<Sparkles className="h-3.5 w-3.5" />}
              label="Mis habilidades"
              onClick={() => toggleQuick('matchSkills')}
            />
            <QuickChip
              active={filters.matchSchedule}
              icon={<Clock3 className="h-3.5 w-3.5" />}
              label="Mi horario"
              onClick={() => toggleQuick('matchSchedule')}
            />
            <QuickChip
              active={filters.matchRegion}
              icon={<MapPin className="h-3.5 w-3.5" />}
              label="Mi región"
              onClick={() => toggleQuick('matchRegion')}
            />
          </div>
        )}

        {showFilters && (
          <div className="mt-4 grid gap-3 border-t border-line pt-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
            <Field label="Categoría">
              <Select value={filters.categoryId} onChange={(event) => set('categoryId', event.target.value)}>
                <option value="">Todas</option>
                {categories.data?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Comuna">
              <Select value={filters.communeId} onChange={(event) => set('communeId', event.target.value)}>
                <option value="">Todas</option>
                {communes.data?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.region} · {item.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Tipo">
              <Select value={filters.type} onChange={(event) => set('type', event.target.value)}>
                <option value="">Todos</option>
                {(['Puntual', 'Fija'] as OfferType[]).map((type) => (
                  <option key={type} value={type}>
                    {offerTypeLabel[type]}
                  </option>
                ))}
              </Select>
            </Field>
            {isAdmin && (
              <Field label="Estado">
                <Select value={filters.status} onChange={(event) => set('status', event.target.value)}>
                  <option value="">Todas</option>
                  <option value="Abierta">Abiertas</option>
                  <option value="Cerrada">Cerradas</option>
                </Select>
              </Field>
            )}
            <Field label="Días disponibles" hint="Puedes seleccionar varios; basta con que la oferta tenga uno.">
              <div className="flex flex-wrap gap-1.5">
                {dayShort.map((day, index) => {
                  const value = String(index + 1)
                  const active = filters.days.includes(value)
                  return (
                    <button
                      key={day}
                      type="button"
                      onClick={() => toggleDay(value)}
                      className={`rounded-full border px-2.5 py-1.5 text-xs font-semibold transition ${
                        active
                          ? 'border-primary bg-primary text-white'
                          : 'border-line bg-surface text-ink-soft hover:border-primary/40 hover:bg-primary-soft/40'
                      }`}
                    >
                      {day}
                    </button>
                  )
                })}
              </div>
            </Field>
            <Field label="Monto mínimo">
              <Input
                type="number"
                min={0}
                placeholder="$"
                value={filters.minAmount}
                onChange={(event) => set('minAmount', event.target.value)}
              />
            </Field>
            <Field label="Monto máximo">
              <Input
                type="number"
                min={0}
                placeholder="$"
                value={filters.maxAmount}
                onChange={(event) => set('maxAmount', event.target.value)}
              />
            </Field>
            <div className="flex items-end gap-2 sm:col-span-2 lg:col-span-3 xl:col-span-6">
              <Field label="Ordenar por" className="w-full sm:w-56">
                <Select value={filters.sort} onChange={(event) => set('sort', event.target.value)}>
                  <option value="recent">Más recientes</option>
                  <option value="amount">Mejor pago</option>
                  <option value="match">Mejor coincidencia</option>
                </Select>
              </Field>
              <Button type="button" variant="ghost" onClick={clear}>
                Limpiar filtros
              </Button>
            </div>
          </div>
        )}

        {activeFilters > 0 && !showFilters && (
          <div className="mt-3 flex flex-wrap items-center gap-2">
            <Filter className="h-3.5 w-3.5 text-muted" />
            {filters.categoryId && (
              <FilterChip
                label={categories.data?.find((item) => item.id === filters.categoryId)?.name ?? 'Categoría'}
                onRemove={() => set('categoryId', '')}
              />
            )}
            {filters.communeId && (
              <FilterChip
                label={communes.data?.find((item) => item.id === filters.communeId)?.name ?? 'Comuna'}
                onRemove={() => set('communeId', '')}
              />
            )}
            {filters.type && <FilterChip label={offerTypeLabel[filters.type as OfferType]} onRemove={() => set('type', '')} />}
            {filters.days.length > 0 && (
              <FilterChip
                label={filters.days.map((day) => dayShort[Number(day) - 1]).join(', ')}
                onRemove={() => setFilters((current) => ({ ...current, days: [] }))}
              />
            )}
            {filters.matchCareer && (
              <FilterChip
                label="Mi carrera"
                onRemove={() => setFilters((current) => ({ ...current, matchCareer: false }))}
              />
            )}
            {filters.matchSkills && (
              <FilterChip
                label="Mis habilidades"
                onRemove={() => setFilters((current) => ({ ...current, matchSkills: false }))}
              />
            )}
            {filters.matchSchedule && (
              <FilterChip
                label="Mi horario"
                onRemove={() => setFilters((current) => ({ ...current, matchSchedule: false }))}
              />
            )}
            {filters.matchRegion && (
              <FilterChip
                label="Mi región"
                onRemove={() => setFilters((current) => ({ ...current, matchRegion: false }))}
              />
            )}
            {isAdmin && filters.status && (
              <FilterChip
                label={filters.status === 'Abierta' ? 'Abiertas' : 'Cerradas'}
                onRemove={() => set('status', '')}
              />
            )}
            {(filters.minAmount || filters.maxAmount) && (
              <FilterChip label="Rango de monto" onRemove={() => setFilters((f) => ({ ...f, minAmount: '', maxAmount: '' }))} />
            )}
          </div>
        )}
      </Card>

      <div className="flex items-center justify-between">
        <p className="text-sm text-muted">
          {offers.data
            ? `${offers.data.totalItems} ${offers.data.totalItems === 1 ? 'oferta encontrada' : 'ofertas encontradas'}`
            : 'Buscando ofertas…'}
        </p>
      </div>

      {offers.isLoading && (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {Array.from({ length: 6 }).map((_, index) => (
            <Skeleton key={index} className="h-60 rounded-3xl" />
          ))}
        </div>
      )}

      {!offers.isLoading && !offers.data?.items.length && (
        <EmptyState
          icon={<Search className="h-6 w-6" />}
          title="No encontramos ofertas con esos filtros"
          description="Prueba ampliando la búsqueda, cambiando de comuna o limpiando los filtros."
          action={<Button variant="outline" onClick={clear}>Limpiar filtros</Button>}
        />
      )}

      <div className={cn('grid gap-4 md:grid-cols-2 xl:grid-cols-3')}>
        {offers.data?.items.map((offer) => <OfferCard key={offer.id} offer={offer} />)}
      </div>

      <Pagination page={offers.data?.page ?? 1} totalPages={offers.data?.totalPages ?? 1} onChange={setPage} />

      {user?.role === 'Estudiante' && (
        <Card className="flex flex-col items-start justify-between gap-4 bg-primary-soft/40 p-5 sm:flex-row sm:items-center">
          <div>
            <p className="font-display text-lg font-semibold text-ink">¿No encuentras lo que buscas?</p>
            <p className="mt-1 text-sm text-muted">
              Mantén tu perfil actualizado: los empleadores también pueden invitarte directamente.
            </p>
          </div>
          <Link
            to="/perfil"
            className="shrink-0 rounded-full bg-ink px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-ink-soft"
          >
            Mejorar mi perfil
          </Link>
        </Card>
      )}
    </div>
  )
}

function FilterChip({ label, onRemove }: { label: string; onRemove: () => void }) {
  return (
    <span className="inline-flex items-center gap-1 rounded-full bg-primary-soft px-2.5 py-1 text-xs font-semibold text-primary-dark">
      {label}
      <button type="button" onClick={onRemove} className="rounded-full p-0.5 hover:bg-primary/10">
        <X className="h-3 w-3" />
      </button>
    </span>
  )
}

function QuickChip({
  active,
  icon,
  label,
  onClick,
}: {
  active: boolean
  icon: ReactNode
  label: string
  onClick: () => void
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={active}
      className={`inline-flex items-center gap-1.5 rounded-full border px-3 py-1.5 text-xs font-semibold transition ${
        active
          ? 'border-primary bg-primary text-white shadow-[0_6px_18px_-10px_rgba(14,124,102,0.9)]'
          : 'border-line bg-surface text-ink-soft hover:border-primary/40 hover:bg-primary-soft/40'
      }`}
    >
      {icon} {label}
    </button>
  )
}
