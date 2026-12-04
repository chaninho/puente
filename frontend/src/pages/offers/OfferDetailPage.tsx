import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  ArrowLeft,
  BriefcaseBusiness,
  CalendarDays,
  CheckCircle2,
  GraduationCap,
  MapPin,
  Pencil,
  Send,
  UsersRound,
  Wallet,
} from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import { dateLong, money, offerTypeLabel, relative } from '@/lib/format'
import type { OfferDetail } from '@/lib/types'
import {
  Alert,
  Avatar,
  Badge,
  Button,
  Card,
  EmptyState,
  PageLoader,
  RatingStars,
} from '@/components/ui'
import { AvailabilityList, TagsList } from '@/components/domain'

export function OfferDetailPage() {
  const { id = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const offer = useQuery({
    queryKey: ['offer', id],
    queryFn: async () => (await api.get<OfferDetail>(`/offers/${id}`)).data,
    enabled: !!id,
  })

  const apply = useMutation({
    mutationFn: async () => api.post(`/offers/${id}/applications`),
    onSuccess: () => {
      toast.success('Postulación enviada. El empleador podrá revisar tu perfil.')
      queryClient.invalidateQueries({ queryKey: ['offer', id] })
      queryClient.invalidateQueries({ queryKey: ['applications-me'] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  const closeOffer = useMutation({
    mutationFn: async () => api.post(`/offers/${id}/close`),
    onSuccess: () => {
      toast.success('Oferta cerrada.')
      queryClient.invalidateQueries({ queryKey: ['offer', id] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  if (offer.isLoading) return <PageLoader />
  if (offer.isError || !offer.data) {
    return (
      <EmptyState
        icon={<BriefcaseBusiness className="h-6 w-6" />}
        title="No encontramos esta oferta"
        description="Puede haber sido cerrada o eliminada."
        action={<Button onClick={() => navigate('/ofertas')}>Volver a ofertas</Button>}
      />
    )
  }

  const data = offer.data
  const isOwner = data.isOwner
  const canApply = user?.role === 'Estudiante' && data.canApply && !data.hasApplied
  const isSingleDay =
    data.type === 'Puntual' &&
    data.startDate != null &&
    data.endDate != null &&
    data.startDate === data.endDate
  const datesSub = isSingleDay
    ? 'Jornada única'
    : data.workDaysCount != null
      ? `${data.workDaysCount} ${data.workDaysCount === 1 ? 'día de trabajo' : 'días de trabajo'}`
      : data.approximateDuration ?? undefined

  return (
    <div className="space-y-6">
      <button
        type="button"
        onClick={() => navigate(-1)}
        className="inline-flex items-center gap-2 text-sm font-semibold text-muted transition hover:text-ink"
      >
        <ArrowLeft className="h-4 w-4" /> Volver
      </button>

      <div className="grid gap-6 lg:grid-cols-[1.5fr_0.85fr]">
        <div className="space-y-6">
          <Card className="p-6 sm:p-8">
            <div className="flex flex-wrap items-center gap-2">
              <Badge tone={data.type === 'Puntual' ? 'info' : 'primary'}>{offerTypeLabel[data.type]}</Badge>
              {data.isScheduleFlexible && <Badge tone="warn">Horario flexible</Badge>}
              {data.availabilityMatch && !data.isScheduleFlexible && (
                <Badge tone="success">
                  <CheckCircle2 className="h-3.5 w-3.5" /> Horario compatible
                </Badge>
              )}
              {user?.role !== 'Estudiante' && (
                <Badge
                  className="ml-auto"
                  tone={data.status === 'Abierta' ? 'success' : 'neutral'}
                >
                  {data.status}
                </Badge>
              )}
            </div>
            <h1 className="mt-4 font-display text-3xl font-semibold leading-tight tracking-tight text-ink sm:text-4xl">
              {data.title}
            </h1>
            <div className="mt-3 flex flex-wrap items-center gap-x-5 gap-y-2 text-sm text-muted">
              <span className="inline-flex items-center gap-1.5">
                <MapPin className="h-4 w-4" /> {data.commune.name}
              </span>
              <span className="inline-flex items-center gap-1.5">
                <BriefcaseBusiness className="h-4 w-4" />
                {data.categories.length ? data.categories.map((item) => item.name).join(' · ') : 'Sin habilidades'}
              </span>
              {data.careers.length > 0 && (
                <span className="inline-flex items-center gap-1.5">
                  <GraduationCap className="h-4 w-4" />
                  {data.careers.map((item) => item.name).join(' · ')}
                </span>
              )}
              <span>Publicada {relative(data.createdAt)}</span>
              <span className="inline-flex items-center gap-1.5">
                <UsersRound className="h-4 w-4" /> {data.applicationCount} postulantes
              </span>
            </div>

            <div className="mt-7 whitespace-pre-line text-[15px] leading-relaxed text-ink-soft">
              {data.description}
            </div>

            <div className="mt-8 grid gap-4 sm:grid-cols-2">
              <InfoTile
                icon={<Wallet className="h-5 w-5" />}
                label="Pago ofrecido"
                value={money(data.amount, data.paymentUnit)}
                sub={data.isNegotiable ? 'Monto conversable' : 'Monto fijo redondeado a miles'}
              />
              <InfoTile
                icon={<CalendarDays className="h-5 w-5" />}
                label="Fechas del servicio"
                value={
                  data.startDate
                    ? isSingleDay
                      ? `Un solo día: ${dateLong(data.startDate)}`
                      : `Inicio: ${dateLong(data.startDate)}\n${
                          data.endDate ? `Fin: ${dateLong(data.endDate)}` : 'Sin fecha de término'
                        }`
                    : 'A coordinar'
                }
                sub={datesSub}
              />
            </div>

            <div className="mt-8">
              <h2 className="font-display text-lg font-semibold text-ink">
                {data.isScheduleFlexible ? 'Disponibilidad referencial' : 'Disponibilidad requerida'}
              </h2>
              {data.isScheduleFlexible && (
                <p className="mt-1 text-sm text-muted">
                  El horario final se acuerda con el estudiante.
                </p>
              )}
              <div className="mt-3">
                {data.availabilities.length ? (
                  <AvailabilityList items={data.availabilities} />
                ) : (
                  <p className="text-sm text-muted">Sin bloques horarios definidos.</p>
                )}
              </div>
            </div>
          </Card>

          {isOwner && (
            <Card className="flex flex-wrap items-center justify-between gap-3 p-5">
              <div>
                <p className="text-sm font-semibold text-ink">Administra esta oferta</p>
                <p className="mt-0.5 text-xs text-muted">
                  Edita los detalles o cierra la oferta.
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button variant="outline" size="sm" onClick={() => navigate(`/ofertas/${data.id}/editar`)}>
                  <Pencil className="h-4 w-4" /> Editar
                </Button>
                {data.status === 'Abierta' && (
                  <Button variant="danger" size="sm" loading={closeOffer.isPending} onClick={() => closeOffer.mutate()}>
                    Cerrar oferta
                  </Button>
                )}
              </div>
            </Card>
          )}
        </div>

        <aside className="space-y-5">
          <Card className="p-5">
            <p className="text-xs font-bold uppercase tracking-[0.16em] text-muted">Empleador</p>
            <div className="mt-3 flex items-start gap-3">
              <Avatar name={data.employer.displayName} size="lg" />
              <div className="min-w-0">
                <p className="font-display text-lg font-semibold text-ink">{data.employer.displayName}</p>
                <p className="text-xs text-muted">
                  {data.employer.type === 'Empresa' ? 'Empresa' : 'Persona natural'}
                  {data.employer.commune ? ` · ${data.employer.commune}` : ''}
                </p>
                <div className="mt-1">
                  <RatingStars value={data.employer.reputation.average} />
                </div>
              </div>
            </div>
            <div className="mt-4">
              <TagsList reputation={data.employer.reputation} limit={4} />
            </div>
            <Link
              to={`/reputacion/${data.employer.id}`}
              className="mt-4 inline-flex text-xs font-semibold text-primary hover:underline"
            >
              Ver reputación completa →
            </Link>
          </Card>

          {isOwner && (
            <Button
              size="lg"
              className="w-full"
              onClick={() => navigate(`/mis-ofertas/${data.id}/postulaciones`)}
            >
              <UsersRound className="h-4 w-4" /> Postulaciones
            </Button>
          )}

          {user?.role === 'Estudiante' && (
            <Card className="p-5">
              {data.hasApplied ? (
                data.myApplicationStatus === 'Rechazada' ? (
                  <Alert tone="danger" title="Postulación rechazada">
                    Otro estudiante fue seleccionado para esta oferta.
                  </Alert>
                ) : data.myApplicationStatus === 'Aceptada' ? (
                  <Alert tone="success" title="Postulación aceptada">
                    El empleador te seleccionó y la conexión ya está activa.
                    <Link to="/conexiones" className="mt-2 block font-semibold underline">
                      Revisar mis conexiones
                    </Link>
                  </Alert>
                ) : (
                  <Alert tone="success" title="Ya postulaste">
                    Tu postulación está siendo revisada. Te avisaremos cuando haya novedades.
                  </Alert>
                )
              ) : data.status === 'Cerrada' ? (
                <Alert tone="neutral">Esta oferta ya está cerrada.</Alert>
              ) : canApply ? (
                <>
                  <h2 className="font-display text-lg font-semibold text-ink">¿Te interesa?</h2>
                  <p className="mt-1 text-sm text-muted">
                    Envía tu postulación con tu perfil actual. El empleador verá tu disponibilidad y
                    reputación, no tus datos de contacto.
                  </p>
                  <Button className="mt-4 w-full" size="lg" loading={apply.isPending} onClick={() => apply.mutate()}>
                    <Send className="h-4 w-4" /> Postular a esta oferta
                  </Button>
                </>
              ) : (
                <Alert tone="warn" title="No puedes postular por ahora">
                  Es posible que tengas una conexión pendiente de respuesta o calificación. Revisa la
                  sección de conexiones.
                  <Link to="/conexiones" className="mt-2 block font-semibold underline">
                    Revisar mis conexiones
                  </Link>
                </Alert>
              )}
            </Card>
          )}

          {!user && (
            <Card className="p-5">
              <h2 className="font-display text-lg font-semibold text-ink">¿Quieres postular?</h2>
              <p className="mt-1 text-sm text-muted">
                Crea tu cuenta de estudiante con correo institucional para enviar tu postulación.
              </p>
              <Button className="mt-4 w-full" onClick={() => navigate('/registro?tipo=estudiante')}>
                Crear cuenta
              </Button>
            </Card>
          )}

          {isOwner && data.status === 'Abierta' && (
            <Alert tone="info" title="Sugerencia">
              Responde a las postulaciones a tiempo. Las conexiones creadas tienen plazos claros para
              confirmar contacto, acuerdo y evaluación.
            </Alert>
          )}
        </aside>
      </div>
    </div>
  )
}

function InfoTile({
  icon,
  label,
  value,
  sub,
}: {
  icon: React.ReactNode
  label: string
  value: React.ReactNode
  sub?: string
}) {
  return (
    <div className="rounded-2xl bg-paper p-4">
      <div className="flex items-center gap-2 text-muted">
        <span className="flex h-8 w-8 items-center justify-center rounded-xl bg-surface text-primary shadow-sm">
          {icon}
        </span>
        <span className="text-xs font-semibold uppercase tracking-wide">{label}</span>
      </div>
      <p className="mt-3 whitespace-pre-line font-display text-lg font-semibold text-ink">
        {value}
      </p>
      {sub && <p className="mt-0.5 text-xs text-muted">{sub}</p>}
    </div>
  )
}
