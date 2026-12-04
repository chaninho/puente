import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowLeft, Check, UserRound, X } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import { dateShort } from '@/lib/format'
import type { Application, OfferDetail } from '@/lib/types'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyState,
  PageLoader,
  RatingStars,
  SectionHeader,
} from '@/components/ui'
import {
  ApplicationStatusBadge,
  AvailabilityList,
  ProfilePhoto,
  TagsList,
} from '@/components/domain'
import { useConfirmDialog } from '@/components/ConfirmDialog'

function compatibilityScore(application: Application, offer: OfferDetail | undefined) {
  if (!offer) return 0

  let score = 0
  const skills = offer.categories.filter((category) =>
    application.student.categories.some((studentCategory) => studentCategory.id === category.id),
  ).length
  score += skills * 2

  if (offer.careers.some((career) => career.name === application.student.career)) score += 3

  const scheduleMatch =
    offer.isScheduleFlexible ||
    offer.availabilities.some((block) =>
      application.student.availabilities.some(
        (available) =>
          available.dayOfWeek === block.dayOfWeek &&
          available.startTime <= block.startTime &&
          available.endTime >= block.endTime,
      ),
    )
  if (scheduleMatch) score += offer.isScheduleFlexible ? 2 : 3

  if (offer.commune.name === application.student.commune) score += 1

  return score
}

export function OfferApplicationsPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { user } = useAuth()
  const [sortMode, setSortMode] = useState<'oldest' | 'compatible'>('oldest')
  const { confirm, dialog } = useConfirmDialog()

  const offer = useQuery({
    queryKey: ['offer', id],
    queryFn: async () => (await api.get<OfferDetail>(`/offers/${id}`)).data,
  })
  const applications = useQuery({
    queryKey: ['offer-applications', id],
    queryFn: async () => (await api.get<Application[]>(`/offers/${id}/applications`)).data,
    enabled: !!id,
  })

  const select = useMutation({
    mutationFn: async (applicationId: string) =>
      (await api.post<{ connectionId: string }>(`/applications/${applicationId}/select`)).data,
    onSuccess: (result) => {
      toast.success('Postulación aceptada. La conexión ya está activa.')
      queryClient.invalidateQueries({ queryKey: ['offer-applications', id] })
      navigate(`/conexiones/${result.connectionId}`)
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  const reject = useMutation({
    mutationFn: async (applicationId: string) =>
      api.post(`/applications/${applicationId}/reject`),
    onSuccess: () => {
      toast.success('Postulación rechazada.')
      queryClient.invalidateQueries({ queryKey: ['offer-applications', id] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  const sortedApplications = useMemo(() => {
    const list = [...(applications.data ?? [])]

    if (sortMode === 'compatible') {
      return list.sort(
        (left, right) =>
          compatibilityScore(right, offer.data) - compatibilityScore(left, offer.data) ||
          new Date(left.createdAt).getTime() - new Date(right.createdAt).getTime(),
      )
    }

    return list.sort(
      (left, right) => new Date(left.createdAt).getTime() - new Date(right.createdAt).getTime(),
    )
  }, [applications.data, offer.data, sortMode])

  if (applications.isLoading) return <PageLoader />

  const pending = applications.data?.filter((item) => item.status === 'Pendiente') ?? []
  const hasSelection = applications.data?.some((item) => item.status === 'Aceptada') ?? false

  return (
    <div className="space-y-6">
      <button
        type="button"
        onClick={() => navigate(-1)}
        className="inline-flex items-center gap-2 text-sm font-semibold text-muted transition hover:text-ink"
      >
        <ArrowLeft className="h-4 w-4" /> Volver
      </button>

      <SectionHeader
        eyebrow="Postulaciones"
        title={offer.data?.title ?? 'Oferta'}
        description={`${applications.data?.length ?? 0} postulaciones recibidas · ${pending.length} pendientes de revisión.`}
        action={
          <div className="flex flex-wrap gap-2">
            <Button
              variant={sortMode === 'oldest' ? 'primary' : 'outline'}
              size="sm"
              onClick={() => setSortMode('oldest')}
            >
              Más antiguas
            </Button>
            <Button
              variant={sortMode === 'compatible' ? 'primary' : 'outline'}
              size="sm"
              onClick={() => setSortMode('compatible')}
            >
              Más compatibles
            </Button>
          </div>
        }
      />

      {hasSelection && (
        <Alert tone="info" title="Oferta con estudiante seleccionado">
          Ya seleccionaste un estudiante para esta oferta. Las demás postulaciones fueron rechazadas
          automáticamente y no se aceptan nuevas selecciones.
        </Alert>
      )}

      {!applications.data?.length && (
        <EmptyState
          icon={<UserRound className="h-6 w-6" />}
          title="Aún no hay postulaciones"
          description="Cuando alguien postule, verás su perfil, disponibilidad y reputación aquí."
        />
      )}

      <div className="space-y-4">
        {sortedApplications.map((application) => (
          <Card
            key={application.id}
            to={`/estudiantes/${application.student.id}?offerId=${id}&applicationId=${application.id}`}
            linkLabel={`Ver perfil de ${application.student.firstName} ${application.student.lastNameInitial}`}
            className="p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
          >
            <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
              <div className="flex min-w-0 flex-1 gap-4">
                <ProfilePhoto
                  fileId={application.student.photoFileId}
                  name={`${application.student.firstName} ${application.student.lastNameInitial}`}
                  size="lg"
                />
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <p className="font-display text-lg font-semibold text-ink">
                      {application.student.firstName} {application.student.lastNameInitial}
                    </p>
                    <ApplicationStatusBadge status={application.status} />
                  </div>
                  <p className="text-xs text-muted">
                    {application.student.career} · {application.student.institution}
                  </p>
                  <div className="mt-2 flex flex-wrap items-center gap-3 text-xs text-muted">
                    <RatingStars value={application.student.reputation.average} />
                    <span>{application.student.commune ?? 'Sin comuna'}</span>
                    <span>Postuló {dateShort(application.createdAt)}</span>
                  </div>
                  <div className="mt-3">
                    <AvailabilityList items={application.student.availabilities} compact />
                  </div>
                  <div className="mt-3">
                    <TagsList reputation={application.student.reputation} limit={4} />
                  </div>
                </div>
              </div>

              <div className="relative z-10 flex w-36 shrink-0 flex-col items-center gap-2">
                {application.status === 'Pendiente' && !hasSelection && (
                  <>
                    <Button
                      size="sm"
                      className="w-full"
                      loading={select.isPending}
                      disabled={reject.isPending}
                      onClick={() =>
                        confirm({
                          title: 'Aceptar postulación',
                          description: `Se creará la conexión inmediatamente con ${application.student.firstName}, se consumirá un cupo del estudiante y se revelará su contacto. Las demás postulaciones de esta oferta se rechazarán automáticamente y la oferta se cerrará.`,
                          confirmLabel: 'Aceptar y rechazar a los demás',
                          onConfirm: () => select.mutate(application.id),
                        })
                      }
                    >
                      <Check className="h-4 w-4" /> Aceptar
                    </Button>
                    <Button
                      size="sm"
                      variant="danger"
                      className="w-full"
                      loading={reject.isPending}
                      disabled={select.isPending}
                      onClick={() =>
                        confirm({
                          title: 'Rechazar postulación',
                          description: `Se rechazará la postulación de ${application.student.firstName} ${application.student.lastNameInitial}. La persona recibirá una notificación.`,
                          confirmLabel: 'Rechazar',
                          tone: 'danger',
                          onConfirm: () => reject.mutate(application.id),
                        })
                      }
                    >
                      <X className="h-4 w-4" /> Rechazar
                    </Button>
                  </>
                )}
                {application.status === 'Aceptada' && (
                  <Badge tone="success">
                    <Check className="h-3.5 w-3.5" /> Estudiante aceptó
                  </Badge>
                )}
                {application.proposalId && (
                  <Link
                    to="/conexiones"
                    className="inline-flex h-9 items-center justify-center rounded-full border border-line px-3 text-xs font-semibold text-ink-soft hover:bg-paper-2"
                  >
                    Ver conexión
                  </Link>
                )}
              </div>
            </div>
          </Card>
        ))}
      </div>

      {user?.role === 'Empleador' && (
        <Alert tone="info" title="¿Cómo funciona?">
          Al enviar una propuesta, el estudiante recibe una notificación y decide si acepta. Si acepta,
          la conexión queda activa y podrás ver sus datos de contacto. Después deberán confirmar acuerdo
          y calificarse mutuamente dentro de los plazos configurados.
        </Alert>
      )}

      {dialog}
    </div>
  )
}
