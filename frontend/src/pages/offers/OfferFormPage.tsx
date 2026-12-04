import { useMutation, useQuery } from '@tanstack/react-query'
import { ArrowLeft, CalendarPlus, Plus, Trash2 } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { dayNames, paymentUnitLabel } from '@/lib/format'
import type { CommuneOption, NamedItem, OfferDetail, OfferType, PaymentUnit } from '@/lib/types'
import {
  Button,
  Card,
  Checkbox,
  Field,
  Input,
  PageLoader,
  SectionHeader,
  Select,
  Textarea,
} from '@/components/ui'
import { SkillPicker } from '@/components/SkillPicker'

interface AvailabilityRow {
  dayOfWeek: number
  startTime: string
  endTime: string
}

interface FormState {
  title: string
  type: OfferType
  description: string
  categoryIds: string[]
  careerIds: string[]
  communeId: string
  startDate: string
  endDate: string
  approximateDuration: string
  workDaysCount: string
  isSingleDay: boolean
  isIndefinite: boolean
  isScheduleFlexible: boolean
  amount: string
  paymentUnit: PaymentUnit | ''
  isNegotiable: boolean
  availabilities: AvailabilityRow[]
}

const initial: FormState = {
  title: '',
  type: 'Puntual',
  description: '',
  categoryIds: [],
  careerIds: [],
  communeId: '',
  startDate: '',
  endDate: '',
  approximateDuration: '',
  workDaysCount: '',
  isSingleDay: false,
  isIndefinite: false,
  isScheduleFlexible: false,
  amount: '',
  paymentUnit: 'Total',
  isNegotiable: false,
  availabilities: [],
}

export function OfferFormPage() {
  const { id } = useParams()
  const isEdit = !!id
  const navigate = useNavigate()
  const [values, setValues] = useState<FormState>(initial)

  const categories = useQuery({
    queryKey: ['catalogs', 'categorias'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/categorias')).data,
  })
  const careers = useQuery({
    queryKey: ['catalogs', 'carreras'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/carreras')).data,
  })
  const communes = useQuery({
    queryKey: ['catalogs', 'comunas'],
    queryFn: async () => (await api.get<CommuneOption[]>('/catalogs/comunas')).data,
  })
  const offer = useQuery({
    queryKey: ['offer', id],
    queryFn: async () => (await api.get<OfferDetail>(`/offers/${id}`)).data,
    enabled: isEdit,
  })

  useEffect(() => {
    if (!offer.data) return
    const data = offer.data
    setValues({
      title: data.title,
      type: data.type,
      description: data.description,
      categoryIds: data.categories.map((item) => item.id),
      careerIds: data.careers.map((item) => item.id),
      communeId: data.commune.id,
      startDate: data.startDate ?? '',
      endDate: data.endDate ?? '',
      approximateDuration: data.approximateDuration ?? '',
      workDaysCount: data.workDaysCount != null ? String(data.workDaysCount) : '',
      isSingleDay:
        data.type === 'Puntual' &&
        data.startDate != null &&
        data.endDate != null &&
        data.startDate === data.endDate,
      isIndefinite: data.isIndefinite,
      isScheduleFlexible: data.isScheduleFlexible,
      amount: data.amount != null ? String(data.amount) : '',
      paymentUnit: data.paymentUnit ?? 'Total',
      isNegotiable: data.isNegotiable,
      availabilities: data.availabilities.map((item) => ({
        dayOfWeek: item.dayOfWeek,
        startTime: item.startTime.slice(0, 5),
        endTime: item.endTime.slice(0, 5),
      })),
    })
  }, [offer.data])

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) =>
    setValues((current) => ({ ...current, [key]: value }))

  const toggle = (key: 'categoryIds' | 'careerIds', id: string, max: number) => {
    setValues((current) => {
      const selected = current[key]
      if (selected.includes(id)) return { ...current, [key]: selected.filter((item) => item !== id) }
      if (selected.length >= max) {
        toast.error(`Puedes seleccionar hasta ${max}.`)
        return current
      }
      return { ...current, [key]: [...selected, id] }
    })
  }

  const mutation = useMutation({
    mutationFn: async () => {
      if (values.title.trim().length < 5) throw new Error('El título debe tener al menos 5 caracteres.')
      if (/\d/.test(values.description))
        throw new Error('La descripción no puede contener números.')
      if (values.description.trim().length < 20)
        throw new Error('La descripción debe tener al menos 20 caracteres.')
      if (!values.categoryIds.length || !values.communeId)
        throw new Error('Selecciona al menos una habilidad y una comuna.')
      if (values.categoryIds.length > 3)
        throw new Error('Puedes seleccionar hasta 3 habilidades.')
      if (values.careerIds.length > 3)
        throw new Error('Puedes seleccionar hasta 3 carreras.')

      const isPuntual = values.type === 'Puntual'
      const isSingleDay = isPuntual && values.isSingleDay
      const endDate = isPuntual
        ? isSingleDay
          ? values.startDate
          : values.endDate
        : values.isIndefinite
          ? null
          : values.endDate

      if (!values.startDate) throw new Error('Indica el inicio del servicio.')
      const isIndefinite = values.type === 'Fija' && values.isIndefinite
      if (!isSingleDay && !endDate && !isIndefinite)
        throw new Error('Indica el fin del servicio o marca la opción indefinida.')
      if (endDate && endDate < values.startDate)
        throw new Error('El fin del servicio debe ser posterior o igual al inicio.')

      const workDaysCount = isPuntual && !isSingleDay && values.workDaysCount
        ? Number(values.workDaysCount)
        : isSingleDay
          ? 1
          : null

      if (workDaysCount != null) {
        if (!Number.isInteger(workDaysCount) || workDaysCount < 1)
          throw new Error('La cantidad de días de trabajo debe ser un número entero mayor que cero.')

        const dayMs = 24 * 60 * 60 * 1000
        const rangeDays =
          Math.round((new Date(endDate!).getTime() - new Date(values.startDate).getTime()) / dayMs) + 1

        if (workDaysCount > rangeDays)
          throw new Error(`La cantidad de días de trabajo no puede superar los ${rangeDays} días del período.`)
      }

      const amount = values.isNegotiable || !values.amount ? null : Number(values.amount)
      if (!values.isNegotiable) {
        if (amount == null || amount <= 0)
          throw new Error('Indica un monto referencial o marca la opción A convenir.')
        if (amount > 99_999_999)
          throw new Error('El monto no puede superar $99.999.999.')
        if (amount % 1000 !== 0)
          throw new Error('El monto debe terminar en 000 (múltiplo de 1.000).')
      }

      const payload = {
        title: values.title.trim(),
        type: values.type,
        description: values.description.trim(),
        categoryIds: values.categoryIds,
        careerIds: values.careerIds,
        communeId: values.communeId,
        startDate: values.startDate || null,
        endDate: endDate || null,
        approximateDuration: values.approximateDuration || null,
        workDaysCount,
        isIndefinite,
        isScheduleFlexible: values.isScheduleFlexible,
        amount,
        paymentUnit: amount == null ? null : values.paymentUnit || null,
        isNegotiable: values.isNegotiable,
        availabilities: values.availabilities.map((item) => ({
          dayOfWeek: item.dayOfWeek,
          startTime: item.startTime.length === 5 ? `${item.startTime}:00` : item.startTime,
          endTime: item.endTime.length === 5 ? `${item.endTime}:00` : item.endTime,
        })),
      }

      if (isEdit) {
        return api.put<OfferDetail>(`/offers/${id}`, payload)
      }
      return api.post<OfferDetail>('/offers', payload)
    },
    onSuccess: (response) => {
      toast.success(isEdit ? 'Oferta actualizada.' : 'Oferta publicada.')
      navigate(`/ofertas/${response.data.id}`)
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  if (isEdit && offer.isLoading) return <PageLoader />

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <button
        type="button"
        onClick={() => navigate(-1)}
        className="inline-flex items-center gap-2 text-sm font-semibold text-muted transition hover:text-ink"
      >
        <ArrowLeft className="h-4 w-4" /> Volver
      </button>

      <SectionHeader
        eyebrow={isEdit ? 'Editar oferta' : 'Nueva oferta'}
        title={isEdit ? 'Ajusta los detalles' : 'Publica una oportunidad'}
        description="Mientras más clara sea la información, mejores postulaciones recibirás."
      />

      <form
        onSubmit={(event) => {
          event.preventDefault()
          mutation.mutate()
        }}
        className="space-y-5"
      >
        <Card className="space-y-4 p-5 sm:p-6">
          <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Lo esencial</p>
          <Field label="Título de la oferta" htmlFor="title">
            <Input
              id="title"
              required
              maxLength={180}
              placeholder="Ej: Garzón/a para evento de fin de semana"
              value={values.title}
              onChange={(event) => set('title', event.target.value)}
            />
          </Field>
          <Field label="Tipo de trabajo" htmlFor="type" className="sm:max-w-xs">
            <Select
              id="type"
              value={values.type}
              onChange={(event) => {
                const type = event.target.value as OfferType
                set('type', type)
                set('isSingleDay', false)
                set('workDaysCount', '')
                if (type === 'Puntual') set('isIndefinite', false)
              }}
            >
              <option value="Puntual">Trabajo puntual</option>
              <option value="Fija">Trabajo fijo</option>
            </Select>
          </Field>

          <Field
            label="Habilidades afines"
            hint="Selecciona hasta 3 habilidades que se necesiten para esta oferta."
          >
            <SkillPicker
              items={categories.data ?? []}
              selected={values.categoryIds}
              onToggle={(id) => toggle('categoryIds', id, 3)}
            />
          </Field>

          <Field
            label="Carreras afines (opcional)"
            hint="Si no seleccionas carreras, la oferta no aparecerá en el filtro «Mi carrera»."
          >
            <div className="flex flex-wrap gap-2">
              {careers.data?.map((item) => {
                const active = values.careerIds.includes(item.id)
                return (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => toggle('careerIds', item.id, 3)}
                    className={`rounded-full border px-3 py-1.5 text-xs font-semibold transition ${
                      active
                        ? 'border-primary bg-primary text-white'
                        : 'border-line bg-surface text-ink-soft hover:border-primary/40 hover:bg-primary-soft/40'
                    }`}
                  >
                    {item.name}
                  </button>
                )
              })}
            </div>
          </Field>

          <Field
            label="Descripción"
            htmlFor="description"
            hint="Incluye tareas, requisitos y cualquier detalle relevante. Mínimo 20 caracteres."
          >
            <Textarea
              id="description"
              required
              minLength={20}
              maxLength={4000}
              className="min-h-36"
              placeholder="Describe el trabajo, las responsabilidades y lo que esperas del estudiante…"
              value={values.description}
              onChange={(event) => set('description', event.target.value.replace(/\d/g, ''))}
            />
          </Field>
        </Card>

        <Card className="space-y-4 p-5 sm:p-6">
          <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">
            Lugar y fechas del servicio
          </p>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Comuna" htmlFor="communeId">
              <Select
                id="communeId"
                required
                value={values.communeId}
                onChange={(event) => set('communeId', event.target.value)}
              >
                <option value="">Selecciona…</option>
                {communes.data?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.region} · {item.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Duración aproximada" htmlFor="duration" hint="Opcional, por ejemplo “3 semanas”.">
              <Input
                id="duration"
                maxLength={120}
                value={values.approximateDuration}
                onChange={(event) => set('approximateDuration', event.target.value)}
              />
            </Field>
          </div>

          {values.type === 'Puntual' && (
            <Checkbox
              checked={values.isSingleDay}
              onChange={(event) => {
                const checked = event.target.checked
                set('isSingleDay', checked)
                if (checked) set('endDate', values.startDate)
              }}
              label="Es un solo día"
              description="La fecha de inicio y fin del servicio serán el mismo día."
            />
          )}

          {values.type === 'Puntual' && values.isSingleDay ? (
            <Field label="Día del servicio" htmlFor="startDate">
              <Input
                id="startDate"
                type="date"
                value={values.startDate}
                onChange={(event) => {
                  set('startDate', event.target.value)
                  set('endDate', event.target.value)
                }}
              />
            </Field>
          ) : (
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Inicio del servicio" htmlFor="startDate">
                <Input
                  id="startDate"
                  type="date"
                  value={values.startDate}
                  onChange={(event) => set('startDate', event.target.value)}
                />
              </Field>
              <Field label="Fin del servicio" htmlFor="endDate">
                <Input
                  id="endDate"
                  type="date"
                  disabled={values.type === 'Fija' && values.isIndefinite}
                  value={values.endDate}
                  onChange={(event) => set('endDate', event.target.value)}
                />
              </Field>
            </div>
          )}

          {values.type === 'Puntual' && !values.isSingleDay && (
            <Field
              label="Cantidad de días de trabajo (opcional)"
              htmlFor="workDaysCount"
              hint="Dentro del período indicado."
            >
              <Input
                id="workDaysCount"
                type="number"
                min={1}
                max={366}
                placeholder="Ej: 3"
                value={values.workDaysCount}
                onChange={(event) => set('workDaysCount', event.target.value)}
              />
            </Field>
          )}

          {values.type === 'Fija' && (
            <Checkbox
              checked={values.isIndefinite}
              onChange={(event) => {
                set('isIndefinite', event.target.checked)
                if (event.target.checked) set('endDate', '')
              }}
              label="Es un trabajo indefinido o sin fecha de término"
            />
          )}
        </Card>

        <Card className="space-y-4 p-5 sm:p-6">
          <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Pago</p>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field
              label="Pago ofrecido (CLP)"
              htmlFor="amount"
              hint="Redondeado a miles · máximo $99.999.999."
            >
              <Input
                id="amount"
                type="number"
                min={0}
                max={99_999_999}
                step={1000}
                disabled={values.isNegotiable}
                placeholder="Ej: 320000"
                value={values.amount}
                onChange={(event) => set('amount', event.target.value)}
                onBlur={() => {
                  const current = Number(values.amount)
                  if (!values.amount || !Number.isFinite(current)) return
                  const rounded = Math.min(99_999_000, Math.max(0, Math.round(current / 1000) * 1000))
                  set('amount', String(rounded))
                }}
              />
            </Field>
            <Field label="Unidad de pago" htmlFor="paymentUnit">
              <Select
                id="paymentUnit"
                disabled={values.isNegotiable}
                value={values.paymentUnit}
                onChange={(event) => set('paymentUnit', event.target.value as PaymentUnit)}
              >
                {(Object.keys(paymentUnitLabel) as PaymentUnit[]).map((unit) => (
                  <option key={unit} value={unit}>
                    {paymentUnitLabel[unit]}
                  </option>
                ))}
              </Select>
            </Field>
          </div>
          <Checkbox
            checked={values.isNegotiable}
            onChange={(event) => set('isNegotiable', event.target.checked)}
            label="El monto es conversable"
            description="Se mostrará “A convenir” en la oferta."
          />
        </Card>

        <Card className="space-y-4 p-5 sm:p-6">
          <div className="flex items-center justify-between">
            <div>
              <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Disponibilidad</p>
              <p className="mt-1 text-xs text-muted">
                Agrega los bloques horarios en que se requiere el trabajo. Puedes cubrir varios días.
              </p>
            </div>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() =>
                setValues((current) => ({
                  ...current,
                  availabilities: [
                    ...current.availabilities,
                    { dayOfWeek: 1, startTime: '09:00', endTime: '13:00' },
                  ],
                }))
              }
            >
              <Plus className="h-4 w-4" /> Agregar bloque
            </Button>
          </div>

          <Checkbox
            checked={values.isScheduleFlexible}
            onChange={(event) => set('isScheduleFlexible', event.target.checked)}
            label="Horario flexible"
            description="Los bloques son referenciales. El horario final se acuerda con el estudiante."
          />

          {!values.availabilities.length && (
            <div className="rounded-2xl bg-paper px-4 py-6 text-center text-sm text-muted">
              <CalendarPlus className="mx-auto mb-2 h-5 w-5" />
              {values.isScheduleFlexible
                ? 'Sin bloques referenciales. El horario se acordará con el estudiante.'
                : 'Sin bloques declarados. Puedes publicar así, pero las coincidencias serán menores.'}
            </div>
          )}

          {values.availabilities.map((row, index) => (
            <div key={index} className="grid items-end gap-3 rounded-2xl border border-line p-3 sm:grid-cols-[1fr_1fr_1fr_auto]">
              <Field label="Día">
                <Select
                  value={row.dayOfWeek}
                  onChange={(event) => {
                    const next = [...values.availabilities]
                    next[index] = { ...row, dayOfWeek: Number(event.target.value) }
                    set('availabilities', next)
                  }}
                >
                  {dayNames.map((day, dayIndex) => (
                    <option key={day} value={dayIndex + 1}>
                      {day}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field label="Desde">
                <Input
                  type="time"
                  value={row.startTime}
                  onChange={(event) => {
                    const next = [...values.availabilities]
                    next[index] = { ...row, startTime: event.target.value }
                    set('availabilities', next)
                  }}
                />
              </Field>
              <Field label="Hasta">
                <Input
                  type="time"
                  value={row.endTime}
                  onChange={(event) => {
                    const next = [...values.availabilities]
                    next[index] = { ...row, endTime: event.target.value }
                    set('availabilities', next)
                  }}
                />
              </Field>
              <Button
                type="button"
                variant="ghost"
                size="icon"
                className="text-danger"
                onClick={() =>
                  set(
                    'availabilities',
                    values.availabilities.filter((_, rowIndex) => rowIndex !== index),
                  )
                }
                aria-label="Eliminar bloque"
              >
                <Trash2 className="h-4 w-4" />
              </Button>
            </div>
          ))}
        </Card>

        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button type="button" variant="outline" onClick={() => navigate(-1)}>
            Cancelar
          </Button>
          <Button type="submit" size="lg" loading={mutation.isPending}>
            {isEdit ? 'Guardar cambios' : 'Publicar oferta'}
          </Button>
        </div>
      </form>
    </div>
  )
}
