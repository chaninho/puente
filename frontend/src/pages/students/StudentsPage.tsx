import { useQuery } from '@tanstack/react-query'
import { Search, SlidersHorizontal, UsersRound, X } from 'lucide-react'
import { useState } from 'react'
import { api } from '@/lib/api'
import { dayNames } from '@/lib/format'
import type { Institution, NamedItem, PagedResult, StudentPublic } from '@/lib/types'
import {
  Button,
  Card,
  EmptyState,
  Field,
  Pagination,
  SectionHeader,
  Select,
  Skeleton,
} from '@/components/ui'
import { StudentCard } from '@/components/domain'

export function StudentsPage() {
  const [query, setQuery] = useState('')
  const [institutionId, setInstitutionId] = useState('')
  const [careerId, setCareerId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [dayOfWeek, setDayOfWeek] = useState('')
  const [sort, setSort] = useState('reputation')
  const [page, setPage] = useState(1)

  const institutions = useQuery({
    queryKey: ['catalogs', 'instituciones'],
    queryFn: async () => (await api.get<Institution[]>('/catalogs/instituciones')).data,
  })
  const careers = useQuery({
    queryKey: ['catalogs', 'carreras'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/carreras')).data,
  })
  const categories = useQuery({
    queryKey: ['catalogs', 'categorias'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/categorias')).data,
  })

  const params = {
    query: query || undefined,
    institutionId: institutionId || undefined,
    careerId: careerId || undefined,
    categoryId: categoryId || undefined,
    dayOfWeek: dayOfWeek || undefined,
    sort,
    page,
    pageSize: 12,
  }

  const students = useQuery({
    queryKey: ['students', params],
    queryFn: async () => (await api.get<PagedResult<StudentPublic>>('/students', { params })).data,
  })

  const clear = () => {
    setQuery('')
    setInstitutionId('')
    setCareerId('')
    setCategoryId('')
    setDayOfWeek('')
    setSort('reputation')
    setPage(1)
  }

  const active = [institutionId, careerId, categoryId, dayOfWeek].filter(Boolean).length

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Talento estudiantil"
        title="Busca estudiantes"
        description="Explora perfiles verificados por institución, carrera, habilidades y disponibilidad."
      />

      <Card className="p-4">
        <form
          onSubmit={(event) => {
            event.preventDefault()
            setPage(1)
            students.refetch()
          }}
          className="flex flex-col gap-3 lg:flex-row"
        >
          <div className="flex flex-1 items-center gap-2 rounded-2xl border border-line bg-paper px-3">
            <Search className="h-4 w-4 text-muted" />
            <input
              value={query}
              onChange={(event) => {
                setQuery(event.target.value)
                setPage(1)
              }}
              placeholder="Busca por nombre, carrera o habilidad…"
              className="h-11 w-full bg-transparent text-sm text-ink outline-none placeholder:text-muted/70"
            />
            {query && (
              <button type="button" onClick={() => setQuery('')} className="text-muted hover:text-ink">
                <X className="h-4 w-4" />
              </button>
            )}
          </div>
          <Button type="submit">
            <SlidersHorizontal className="h-4 w-4" /> Aplicar
          </Button>
        </form>

        <div className="mt-4 grid gap-3 border-t border-line pt-4 sm:grid-cols-2 lg:grid-cols-4">
          <Field label="Institución">
            <Select
              value={institutionId}
              onChange={(event) => {
                setInstitutionId(event.target.value)
                setPage(1)
              }}
            >
              <option value="">Todas</option>
              {institutions.data?.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Carrera">
            <Select
              value={careerId}
              onChange={(event) => {
                setCareerId(event.target.value)
                setPage(1)
              }}
            >
              <option value="">Todas</option>
              {careers.data?.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Habilidad">
            <Select
              value={categoryId}
              onChange={(event) => {
                setCategoryId(event.target.value)
                setPage(1)
              }}
            >
              <option value="">Todas</option>
              {categories.data?.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Disponible el">
            <Select
              value={dayOfWeek}
              onChange={(event) => {
                setDayOfWeek(event.target.value)
                setPage(1)
              }}
            >
              <option value="">Cualquier día</option>
              {dayNames.map((day, index) => (
                <option key={day} value={index + 1}>
                  {day}
                </option>
              ))}
            </Select>
          </Field>
        </div>

        <div className="mt-3 flex flex-wrap items-center gap-3">
          <Field label="Ordenar por" className="w-52">
            <Select
              value={sort}
              onChange={(event) => {
                setSort(event.target.value)
                setPage(1)
              }}
            >
              <option value="reputation">Mejor reputación</option>
              <option value="recent">Más recientes</option>
              <option value="availability">Mayor disponibilidad</option>
            </Select>
          </Field>
          {active > 0 && (
            <Button type="button" variant="ghost" size="sm" onClick={clear} className="mt-5">
              Limpiar filtros
            </Button>
          )}
        </div>
      </Card>

      <p className="text-sm text-muted">
        {students.data
          ? `${students.data.totalItems} ${students.data.totalItems === 1 ? 'estudiante' : 'estudiantes'} disponibles`
          : 'Buscando estudiantes…'}
      </p>

      {students.isLoading && (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {Array.from({ length: 6 }).map((_, index) => (
            <Skeleton key={index} className="h-64 rounded-3xl" />
          ))}
        </div>
      )}

      {!students.isLoading && !students.data?.items.length && (
        <EmptyState
          icon={<UsersRound className="h-6 w-6" />}
          title="No encontramos estudiantes con esos filtros"
          description="Prueba con otra carrera, habilidad o día de disponibilidad."
          action={<Button variant="outline" onClick={clear}>Limpiar filtros</Button>}
        />
      )}

      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        {students.data?.items.map((student) => <StudentCard key={student.id} student={student} />)}
      </div>

      <Pagination page={students.data?.page ?? 1} totalPages={students.data?.totalPages ?? 1} onChange={setPage} />
    </div>
  )
}
