import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Clock3, RotateCcw, Save, ShieldAlert, UsersRound, Wallet, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { cn } from '@/lib/cn'
import type { Settings } from '@/lib/types'
import {
  Alert,
  Button,
  Card,
  Field,
  Input,
  PageLoader,
  SectionHeader,
} from '@/components/ui'

interface SettingField {
  key: string
  label: string
  hint: string
  type: 'number' | 'text' | 'words' | 'boolean'
  min?: number
  max?: number
}

const groups: { title: string; icon: React.ReactNode; description: string; fields: SettingField[] }[] = [
  {
    title: 'Plazos de conexión',
    icon: <Clock3 className="h-5 w-5" />,
    description:
      'Definen cuánto tiempo tienen las partes para responder y evaluar. Los bloqueos y cierres se calculan automáticamente. Si la oferta tiene fecha de término, la evaluación se habilita ese día (sea de un día, varios días o un período).',
    fields: [
      {
        key: 'Gate.DiasEspera',
        label: 'Días de bloqueo por respuesta pendiente',
        hint: 'Máximo de días que una respuesta pendiente mantiene bloqueadas las nuevas conexiones u ofertas, contados desde que se cumple el plazo de contacto. No cierra la conexión: al cumplirse el plazo, el bloqueo se libera.',
        type: 'number',
        min: 1,
        max: 90,
      },
      {
        key: 'Conexion.SinRespuestaDias',
        label: 'Días para cerrar por falta de respuesta',
        hint: 'Es el plazo de contacto para ofertas sin fecha o indefinidas (en ofertas con fecha se usa como tope hasta el inicio del trabajo). También define cuántos días hay para responder o cerrar por «Sin respuesta» desde que se cumple el plazo de contacto.',
        type: 'number',
        min: 1,
        max: 90,
      },
      {
        key: 'Calificacion.EsperaDias',
        label: 'Días de espera para habilitar evaluación sin fecha de término',
        hint: 'Se usa en invitaciones directas sin oferta y ofertas indefinidas o sin fecha de término. Si la oferta tiene fecha de término, la evaluación se habilita ese día (sea de un día, varios días o un período).',
        type: 'number',
        min: 1,
        max: 90,
      },
      {
        key: 'Calificacion.VentanaDias',
        label: 'Días para calificar',
        hint: 'Tiempo disponible para evaluar desde que la calificación se habilita. Al vencer, la conexión se finaliza, se libera el bloqueo y ya no se puede calificar.',
        type: 'number',
        min: 1,
        max: 90,
      },
    ],
  },
  {
    title: 'Penalizaciones',
    icon: <ShieldAlert className="h-5 w-5" />,
    description:
      'Umbrales de etiquetas negativas acumuladas. Deben ser crecientes: advertencia < suspensión < permanente.',
    fields: [
      {
        key: 'Penalizacion.AdvertenciaUmbral',
        label: 'Umbral de advertencia',
        hint: 'Cantidad de etiquetas negativas que activa una advertencia.',
        type: 'number',
        min: 1,
        max: 50,
      },
      {
        key: 'Penalizacion.SuspensionUmbral',
        label: 'Umbral de suspensión',
        hint: 'Cantidad de etiquetas negativas que activa la suspensión.',
        type: 'number',
        min: 1,
        max: 50,
      },
      {
        key: 'Penalizacion.SuspensionDias',
        label: 'Días de suspensión',
        hint: 'Duración de la suspensión temporal.',
        type: 'number',
        min: 1,
        max: 365,
      },
      {
        key: 'Penalizacion.PermanenteUmbral',
        label: 'Umbral de bloqueo permanente',
        hint: 'Cantidad de etiquetas negativas que bloquea la cuenta.',
        type: 'number',
        min: 1,
        max: 100,
      },
    ],
  },
  {
    title: 'Monetización y cupos',
    icon: <Wallet className="h-5 w-5" />,
    description:
      'Configuración visual del modelo de cupos y precios. Por ahora es solo referencial: el prototipo no aplica límites ni cobros reales.',
    fields: [
      {
        key: 'Cupos.Habilitado',
        label: 'Habilitar cupos',
        hint: 'Solo visual por ahora: no descuenta ni limita cupos reales.',
        type: 'boolean',
      },
      {
        key: 'Cupos.InicialesGratis',
        label: 'Cupos gratuitos iniciales',
        hint: 'Cantidad de cupos gratuitos al crear la cuenta.',
        type: 'number',
        min: 0,
        max: 1000,
      },
      {
        key: 'Cupos.MensualesGratis',
        label: 'Cupos gratuitos mensuales',
        hint: 'Cantidad de cupos gratuitos que se renuevan cada mes.',
        type: 'number',
        min: 0,
        max: 1000,
      },
      {
        key: 'Cupos.PackCantidad',
        label: 'Cupos por pack adicional',
        hint: 'Cantidad de cupos que incluye un pack de conexiones.',
        type: 'number',
        min: 1,
        max: 1000,
      },
      {
        key: 'Cupos.PrecioSuscripcionCLP',
        label: 'Precio suscripción mensual (CLP)',
        hint: 'Valor referencial de la suscripción mensual.',
        type: 'number',
        min: 0,
        max: 9999999,
      },
      {
        key: 'Cupos.PrecioPackCLP',
        label: 'Precio pack de cupos (CLP)',
        hint: 'Valor referencial del pack de cupos adicionales.',
        type: 'number',
        min: 0,
        max: 9999999,
      },
    ],
  },
  {
    title: 'Cuentas sospechosas',
    icon: <UsersRound className="h-5 w-5" />,
    description:
      'Detección automática de nombres con letras repetidas, consonantes seguidas o secuencias de teclado, más las palabras reservadas. Las cuentas marcadas pasan a revisión manual y no se bloquean.',
    fields: [
      {
        key: 'Cuenta.Sospechosa.Palabras',
        label: 'Palabras reservadas',
        hint: 'Se comparan contra nombres y apellidos. Agrega una palabra a la vez, sin espacios.',
        type: 'words',
      },
    ],
  },
]

const allFields = groups.flatMap((group) => group.fields)

function WordsInput({
  value,
  onChange,
}: {
  value: string
  onChange: (value: string) => void
}) {
  const [draft, setDraft] = useState('')
  const words = value
    .split(',')
    .map((word) => word.trim())
    .filter(Boolean)

  const add = () => {
    const word = draft.trim().toLowerCase()
    if (!word) return
    if (/\s/.test(word)) {
      toast.error('La palabra no puede contener espacios.')
      return
    }
    if (word.length < 2) {
      toast.error('La palabra debe tener al menos 2 caracteres.')
      return
    }
    if (words.includes(word)) {
      toast.error('Esa palabra ya está en la lista.')
      return
    }
    onChange([...words, word].join(','))
    setDraft('')
  }

  return (
    <div className="space-y-3">
      <div className="flex gap-2">
        <Input
          value={draft}
          placeholder="Ej: prueba"
          onChange={(event) => setDraft(event.target.value)}
          onKeyDown={(event) => {
            if (event.key === 'Enter') {
              event.preventDefault()
              add()
            }
          }}
        />
        <Button type="button" variant="outline" onClick={add}>
          Agregar
        </Button>
      </div>
      <div className="flex min-h-11 flex-wrap items-center gap-2 rounded-2xl border border-line bg-paper/60 p-3">
        {words.length === 0 ? (
          <span className="text-xs text-muted">Sin palabras reservadas.</span>
        ) : (
          words.map((word) => (
            <span
              key={word}
              className="inline-flex items-center gap-1 rounded-full bg-surface px-3 py-1 text-xs font-medium text-ink shadow-sm"
            >
              {word}
              <button
                type="button"
                aria-label={`Quitar ${word}`}
                className="rounded-full p-0.5 text-muted transition hover:bg-paper-2 hover:text-danger"
                onClick={() => onChange(words.filter((candidate) => candidate !== word).join(','))}
              >
                <X className="h-3 w-3" />
              </button>
            </span>
          ))
        )}
      </div>
    </div>
  )
}

export function AdminSettingsPage() {
  const queryClient = useQueryClient()
  const settings = useQuery({
    queryKey: ['admin-settings'],
    queryFn: async () => (await api.get<Settings>('/admin/settings')).data,
  })

  const [values, setValues] = useState<Record<string, string>>({})

  useEffect(() => {
    if (settings.data) setValues(settings.data.values)
  }, [settings.data])

  const save = useMutation({
    mutationFn: async () => {
      const warning = Number(values['Penalizacion.AdvertenciaUmbral'])
      const suspension = Number(values['Penalizacion.SuspensionUmbral'])
      const permanent = Number(values['Penalizacion.PermanenteUmbral'])
      if (!(warning < suspension && suspension < permanent)) {
        throw new Error(
          'Los umbrales de penalización deben ser crecientes: advertencia < suspensión < permanente.',
        )
      }

      const reservedWords = (values['Cuenta.Sospechosa.Palabras'] ?? '')
        .split(',')
        .map((word) => word.trim())
        .filter(Boolean)
      if (reservedWords.some((word) => /\s/.test(word))) {
        throw new Error('Las palabras reservadas no pueden contener espacios.')
      }

      const { data } = await api.put<Settings>('/admin/settings', { values })
      return data
    },
    onSuccess: () => {
      toast.success('Configuración guardada.')
      queryClient.invalidateQueries({ queryKey: ['admin-settings'] })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  if (settings.isLoading) return <PageLoader />
  if (settings.isError) {
    return <Alert tone="danger">No pudimos cargar la configuración de la plataforma.</Alert>
  }

  const changed = allFields.some((field) => values[field.key] !== (settings.data?.values[field.key] ?? ''))

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <SectionHeader
        eyebrow="Administración"
        title="Umbrales y plazos"
        description="Ajusta las reglas globales de Puente. Los cambios aplican a nuevas operaciones y a procesos automáticos."
        action={
          <Button loading={save.isPending} onClick={() => save.mutate()}>
            <Save className="h-4 w-4" /> Guardar configuración
          </Button>
        }
      />

      {changed && <Alert tone="warn">Tienes cambios sin guardar.</Alert>}

      {groups.map((group) => (
        <Card key={group.title} className="p-5 sm:p-6">
          <div className="flex items-start gap-3">
            <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-2xl bg-primary-soft text-primary">
              {group.icon}
            </span>
            <div>
              <h2 className="font-display text-lg font-semibold text-ink">{group.title}</h2>
              <p className="mt-0.5 text-sm text-muted">{group.description}</p>
            </div>
          </div>

          <div className="mt-5 grid gap-4 sm:grid-cols-2">
            {group.fields.map((field) => (
              <Field
                key={field.key}
                label={field.label}
                hint={field.hint}
                htmlFor={field.type === 'words' || field.type === 'boolean' ? undefined : field.key}
              >
                {field.type === 'words' ? (
                  <WordsInput
                    value={values[field.key] ?? ''}
                    onChange={(value) =>
                      setValues((current) => ({ ...current, [field.key]: value }))
                    }
                  />
                ) : field.type === 'boolean' ? (
                  (() => {
                    const enabled = values[field.key] === 'true'
                    return (
                      <button
                        type="button"
                        role="switch"
                        aria-checked={enabled}
                        onClick={() =>
                          setValues((current) => ({
                            ...current,
                            [field.key]: enabled ? 'false' : 'true',
                          }))
                        }
                        className={cn(
                          'flex h-11 items-center justify-between rounded-2xl border px-4 text-sm font-semibold transition',
                          enabled
                            ? 'border-primary bg-primary-soft text-primary-dark'
                            : 'border-line bg-surface text-muted hover:border-primary/40',
                        )}
                      >
                        {enabled ? 'Habilitado' : 'Deshabilitado'}
                        <span
                          className={cn(
                            'relative h-6 w-11 rounded-full transition',
                            enabled ? 'bg-primary' : 'bg-line',
                          )}
                        >
                          <span
                            className={cn(
                              'absolute top-0.5 h-5 w-5 rounded-full bg-surface shadow transition',
                              enabled ? 'left-[22px]' : 'left-0.5',
                            )}
                          />
                        </span>
                      </button>
                    )
                  })()
                ) : (
                  <Input
                    id={field.key}
                    type={field.type === 'number' ? 'number' : 'text'}
                    min={field.min}
                    max={field.max}
                    value={values[field.key] ?? ''}
                    onChange={(event) =>
                      setValues((current) => ({ ...current, [field.key]: event.target.value }))
                    }
                  />
                )}
              </Field>
            ))}
          </div>
        </Card>
      ))}

      <Card className="flex flex-wrap items-center justify-between gap-3 bg-paper p-4">
        <p className="text-xs text-muted">
          Última actualización por administración. Los valores por defecto se restauran solo si se
          eliminan de la base de datos.
        </p>
        <div className="flex gap-2">
          <Button
            variant="outline"
            size="sm"
            onClick={() => {
              setValues(settings.data?.values ?? {})
              toast.info('Cambios descartados.')
            }}
          >
            <RotateCcw className="h-4 w-4" /> Descartar
          </Button>
          <Button size="sm" loading={save.isPending} onClick={() => save.mutate()}>
            <Save className="h-4 w-4" /> Guardar
          </Button>
        </div>
      </Card>
    </div>
  )
}
