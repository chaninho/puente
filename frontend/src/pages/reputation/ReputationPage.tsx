import { useQuery } from '@tanstack/react-query'
import { ArrowLeft, ShieldAlert, Sparkles, Star } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api } from '@/lib/api'
import type { EmployerMinimal, Reputation, StudentPublic } from '@/lib/types'
import { Alert, Badge, Button, Card, PageLoader, SectionHeader } from '@/components/ui'
import { ReputationBlock } from '@/components/domain'

export function ReputationPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()

  const reputation = useQuery({
    queryKey: ['reputation', id],
    queryFn: async () => (await api.get<Reputation>(`/users/${id}/reputation`)).data,
    enabled: !!id,
  })

  const student = useQuery({
    queryKey: ['student', id],
    enabled: !!id,
    retry: false,
    queryFn: async () => (await api.get<StudentPublic>(`/students/${id}`)).data,
  })

  const employer = useQuery({
    queryKey: ['employer', id],
    enabled: !!id && student.isError,
    retry: false,
    queryFn: async () => (await api.get<EmployerMinimal>(`/employers/${id}`)).data,
  })

  if (reputation.isLoading) return <PageLoader />
  if (reputation.isError || !reputation.data) {
    return (
      <div className="space-y-4">
        <Alert tone="danger" title="No pudimos cargar la reputación">
          El perfil puede no existir o no tienes acceso a él.
        </Alert>
        <Button variant="outline" onClick={() => navigate(-1)}>
          <ArrowLeft className="h-4 w-4" /> Volver
        </Button>
      </div>
    )
  }

  const data = reputation.data
  const name = student.data
    ? `${student.data.firstName} ${student.data.lastNameInitial}`
    : employer.data?.displayName
  const subtitle = student.data
    ? `${student.data.career} · ${student.data.institution}`
    : employer.data
      ? `${employer.data.type === 'Empresa' ? 'Empresa' : 'Persona natural'}${
          employer.data.commune ? ` · ${employer.data.commune}` : ''
        }`
      : null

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
        eyebrow="Reputación"
        title={name ?? 'Reputación del usuario'}
        description={
          subtitle ??
          'Historial construido a partir de evaluaciones de conexiones concretadas. Cada evaluador aporta una etiqueta.'
        }
      />

      <Card className="overflow-hidden">
        <div className="bg-gradient-to-br from-ink to-ink-soft p-6 text-white sm:p-8">
          <div className="flex flex-wrap items-center justify-between gap-6">
            <div>
              <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent">
                Puntaje promedio
              </p>
              <div className="mt-2 flex items-baseline gap-2">
                <span className="font-display text-5xl font-bold">
                  {data.average != null ? data.average.toFixed(1) : '—'}
                </span>
                <span className="text-lg text-white/50">/ 5</span>
              </div>
              <p className="mt-1 text-sm text-white/60">
                {data.count === 0
                  ? 'Sin evaluaciones todavía'
                  : `${data.count} ${data.count === 1 ? 'evaluación registrada' : 'evaluaciones registradas'}`}
              </p>
            </div>
            <div className="flex gap-2">
              {[1, 2, 3, 4, 5].map((value) => (
                <Star
                  key={value}
                  className={
                    data.average != null && value <= Math.round(data.average)
                      ? 'h-7 w-7 fill-accent text-accent'
                      : 'h-7 w-7 text-white/25'
                  }
                />
              ))}
            </div>
          </div>
        </div>

        <div className="grid gap-4 p-6 sm:grid-cols-3">
          <Metric label="Evaluaciones" value={String(data.count)} />
          <Metric label="Etiquetas distintas" value={String(data.tags.length)} />
          <Metric
            label="Etiquetas negativas"
            value={String(data.negativeTagCount)}
            tone={data.negativeTagCount > 0 ? 'danger' : 'success'}
          />
        </div>
      </Card>

      {data.isRestricted && (
        <Alert tone="danger" title="Restricción activa">
          <span className="inline-flex items-center gap-2">
            <ShieldAlert className="h-4 w-4" /> {data.restrictionMessage}
          </span>
        </Alert>
      )}

      <Card className="p-6">
        <h2 className="flex items-center gap-2 font-display text-lg font-semibold text-ink">
          <Sparkles className="h-5 w-5 text-accent" /> Etiquetas recibidas
        </h2>
        <p className="mt-1 text-sm text-muted">
          Cada evaluador puede asignar una etiqueta por conexión. Aquí se agrupan las etiquetas de
          distintas personas.
        </p>
        <div className="mt-4">
          <ReputationBlock reputation={data} />
        </div>
      </Card>

      <Card className="p-6">
        <h2 className="font-display text-base font-semibold text-ink">¿Cómo se calcula?</h2>
        <ul className="mt-3 space-y-2 text-sm text-muted">
          <li>• Solo las conexiones concretadas con acuerdo habilitan puntaje y etiqueta.</li>
          <li>• Si el estudiante no fue contactado, puede registrar una etiqueta sin puntaje.</li>
          <li>• Un mismo evaluador no puede duplicar su etiqueta: puede actualizarla.</li>
          <li>• Las etiquetas negativas reiteradas activan advertencias y suspensiones.</li>
        </ul>
        <div className="mt-4 flex flex-wrap gap-2">
          <Badge tone="success">Positiva</Badge>
          <Badge tone="danger">Negativa</Badge>
        </div>
      </Card>

      {!student.data && !employer.data && (
        <p className="text-center text-xs text-muted">
          <Link to="/ofertas" className="font-semibold text-primary hover:underline">
            Explora ofertas
          </Link>{' '}
          para conocer más perfiles.
        </p>
      )}
    </div>
  )
}

function Metric({
  label,
  value,
  tone = 'primary',
}: {
  label: string
  value: string
  tone?: 'primary' | 'danger' | 'success'
}) {
  const toneClass =
    tone === 'danger'
      ? 'bg-danger-soft text-danger'
      : tone === 'success'
        ? 'bg-success-soft text-success'
        : 'bg-primary-soft text-primary'
  return (
    <div className="rounded-2xl bg-paper p-4">
      <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-semibold ${toneClass}`}>
        {label}
      </span>
      <p className="mt-2 font-display text-2xl font-bold text-ink">{value}</p>
    </div>
  )
}
