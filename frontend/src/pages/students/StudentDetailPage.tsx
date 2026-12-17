import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  ArrowLeft,
  ArrowRight,
  BadgeCheck,
  Check,
  Clock3,
  GraduationCap,
  Send,
  Sparkles,
} from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import type { OfferListItem, PagedResult, StudentPublic } from '@/lib/types'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyState,
  Field,
  Modal,
  PageLoader,
  Select,
  SectionHeader,
} from '@/components/ui'
import {
  AvailabilityList,
  PhotoLightbox,
  ReputationBlock,
  StudentVerificationNotice,
} from '@/components/domain'
import { StudentHeaderCard } from '@/components/StudentHeaderCard'
import { useConfirmDialog } from '@/components/ConfirmDialog'

export function StudentDetailPage() {
  const { id = '' } = useParams()
  const [params] = useSearchParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const [offerId, setOfferId] = useState('')
  const [contactTime, setContactTime] = useState('')
  const [photoOpen, setPhotoOpen] = useState(false)
  const { confirm, dialog } = useConfirmDialog()
  const contextOfferId = params.get('offerId')
  const applicationId = params.get('applicationId')
  const fromApplication =
    user?.role === 'Empleador' && Boolean(contextOfferId && applicationId)

  const student = useQuery({
    queryKey: ['student', id],
    queryFn: async () => (await api.get<StudentPublic>(`/students/${id}`)).data,
    enabled: !!id,
  })

  const offers = useQuery({
    queryKey: ['my-offers', 'invite'],
    enabled: user?.role === 'Empleador',
    queryFn: async () =>
      (
        await api.get<PagedResult<OfferListItem>>('/employers/me/offers', {
          params: { page: 1, pageSize: 50 },
        })
      ).data,
  })

  const interest = useMutation({
    mutationFn: async () =>
      api.post(`/students/${id}/interest`, {
        offerId: offerId || null,
        estimatedContactTime: contactTime || null,
      }),
    onSuccess: () => {
      toast.success('Propuesta enviada. El estudiante decidirá si acepta.')
      setOpen(false)
      setOfferId('')
      setContactTime('')
      queryClient.invalidateQueries({ queryKey: ['proposals'] })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const acceptApplication = useMutation({
    mutationFn: async (idToSelect: string) =>
      (await api.post<{ connectionId: string }>(`/applications/${idToSelect}/select`)).data,
    onSuccess: (result) => {
      toast.success('Postulación aceptada. La conexión ya está activa.')
      void queryClient.invalidateQueries({ queryKey: ['offer-applications', contextOfferId] })
      navigate(`/conexiones/${result.connectionId}`)
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  if (student.isLoading) return <PageLoader />
  if (student.isError || !student.data) {
    return (
      <EmptyState
        icon={<GraduationCap className="h-6 w-6" />}
        title="No encontramos este perfil"
        description="Puede que el estudiante ya no esté disponible."
        action={<Button onClick={() => navigate('/estudiantes')}>Volver a estudiantes</Button>}
      />
    )
  }

  const data = student.data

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
        eyebrow="Perfil estudiantil"
        title={`${data.firstName} ${data.lastNameInitial}`}
        description="Los datos de contacto se comparten solo cuando el estudiante acepta una propuesta."
      />

      <div className="grid gap-6 lg:grid-cols-[1.35fr_0.85fr]">
        <div className="space-y-6">
          <StudentHeaderCard
            photoFileId={data.photoFileId}
            name={`${data.firstName} ${data.lastNameInitial}`}
            displayName={`${data.firstName} ${data.lastNameInitial}`}
            badges={
              <>
                {data.recentlyActive && (
                  <Badge tone="success">
                    <Sparkles className="h-3.5 w-3.5" /> Activo recientemente
                  </Badge>
                )}
                {data.isStudentVerified && (
                  <Badge tone="success">
                    <BadgeCheck className="h-3.5 w-3.5" /> Condición de estudiante verificada
                  </Badge>
                )}
              </>
            }
            career={data.career}
            institution={data.institution}
            commune={data.commune}
            reputation={data.reputation}
            categories={data.categories}
            languages={data.languages}
            onPhotoClick={data.photoFileId ? () => setPhotoOpen(true) : undefined}
          />

          <Card className="p-6">
            <div className="flex items-center gap-2">
              <Clock3 className="h-5 w-5 text-primary" />
              <h2 className="font-display text-lg font-semibold text-ink">Disponibilidad semanal</h2>
            </div>
            <div className="mt-4">
              <AvailabilityList items={data.availabilities} />
            </div>
          </Card>

          <Card className="p-6">
            <h2 className="font-display text-lg font-semibold text-ink">Reputación</h2>
            <p className="mt-1 text-sm text-muted">
              Construida a partir de evaluaciones de empleadores en conexiones concretadas.
            </p>
            <div className="mt-4">
              <ReputationBlock reputation={data.reputation} />
            </div>
            <Link
              to={`/reputacion/${data.id}`}
              className="mt-4 inline-flex text-xs font-semibold text-primary hover:underline"
            >
              Ver historial completo →
            </Link>
          </Card>
        </div>

        <aside className="space-y-5">
          {user?.role === 'Empleador' ? (
            <Card className="p-5">
              <h2 className="font-display text-lg font-semibold text-ink">
                {data.connectionId
                  ? 'Conexión activa'
                  : fromApplication
                    ? 'Postulación recibida'
                    : '¿Te interesa este perfil?'}
              </h2>
              <p className="mt-1 text-sm text-muted">
                {data.connectionId
                  ? 'Ya tienes una conexión con esta estudiante. Revisa su contacto, biografía, foto y certificado.'
                  : fromApplication
                    ? 'Acepta la postulación para crear la conexión. Las demás postulaciones de la oferta se rechazarán automáticamente y la oferta se cerrará.'
                    : 'Envía una propuesta de contacto. Si el estudiante la acepta, podrás ver su correo, teléfono, foto, biografía y certificado.'}
              </p>
              {data.connectionId ? (
                <Link
                  to={`/conexiones/${data.connectionId}`}
                  className="mt-4 inline-flex h-11 w-full items-center justify-center gap-2 rounded-full bg-primary px-5 text-sm font-semibold text-white transition hover:bg-primary-dark"
                >
                  Ver conexión y certificado
                  <ArrowRight className="h-4 w-4" />
                </Link>
              ) : fromApplication ? (
                <Button
                  className="mt-4 w-full"
                  loading={acceptApplication.isPending}
                  onClick={() =>
                    confirm({
                      title: 'Aceptar postulación',
                      description: `Se creará la conexión inmediatamente con ${data.firstName}, se consumirá un cupo del estudiante y se revelará su contacto. Las demás postulaciones de esta oferta se rechazarán automáticamente y la oferta se cerrará.`,
                      confirmLabel: 'Aceptar y rechazar a los demás',
                      onConfirm: () => acceptApplication.mutate(applicationId!),
                    })
                  }
                >
                  <Check className="h-4 w-4" /> Aceptar postulación
                </Button>
              ) : (
                <Button className="mt-4 w-full" onClick={() => setOpen(true)}>
                  <Send className="h-4 w-4" /> Invitar a conectar
                </Button>
              )}
              <StudentVerificationNotice className="mt-4" />
            </Card>
          ) : (
            <Card className="p-5">
              <h2 className="font-display text-lg font-semibold text-ink">Sobre este perfil</h2>
              <p className="mt-1 text-sm text-muted">
                Solo los empleadores pueden enviar propuestas directas. Si eres estudiante, explora las
                ofertas publicadas y postula.
              </p>
              <Link
                to="/ofertas"
                className="mt-4 inline-flex h-11 w-full items-center justify-center rounded-full bg-primary px-5 text-sm font-semibold text-white"
              >
                Explorar ofertas
              </Link>
            </Card>
          )}

          {user?.role === 'Estudiante' && (
            <Card className="p-5">
              <h2 className="font-display text-base font-semibold text-ink">Cómo proteger tu contacto</h2>
              <ul className="mt-3 space-y-2 text-xs text-muted">
                <li>• Tu correo y teléfono no se muestran públicamente.</li>
                <li>• Solo se revelan al aceptar una propuesta o ser seleccionado en una oferta.</li>
                <li>• Puedes rechazar propuestas sin penalización.</li>
              </ul>
            </Card>
          )}
        </aside>
      </div>

      {dialog}

      <Modal
        open={open}
        onOpenChange={setOpen}
        title={`Invitar a ${data.firstName} a conectar`}
        description="La propuesta llegará a su panel. Podrá aceptarla o rechazarla."
        footer={
          <>
            <Button variant="outline" onClick={() => setOpen(false)}>
              Cancelar
            </Button>
            <Button loading={interest.isPending} onClick={() => interest.mutate()}>
              Enviar propuesta
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          <Field label="Oferta asociada" hint="Opcional. Puedes invitar sin una oferta publicada.">
            <Select value={offerId} onChange={(event) => setOfferId(event.target.value)}>
              <option value="">Sin oferta específica</option>
              {offers.data?.items
                .filter((offer) => offer.status === 'Abierta')
                .map((offer) => (
                  <option key={offer.id} value={offer.id}>
                    {offer.title}
                  </option>
                ))}
            </Select>
          </Field>
          <Field
            label="Tiempo para contactar tras la aceptación"
            hint="Opcional. El plazo se cuenta desde que el estudiante acepta la invitación. Con «El mismo día» podrá confirmar contacto de inmediato."
          >
            <Select value={contactTime} onChange={(event) => setContactTime(event.target.value)}>
              <option value="">Sin preferencia</option>
              <option value="El mismo día">El mismo día</option>
              <option value="En 2 días">En 2 días</option>
              <option value="Esta semana">Esta semana</option>
              <option value="La próxima semana">La próxima semana</option>
              <option value="En 2 semanas">En 2 semanas</option>
              <option value="Este mes">Este mes</option>
              <option value="A convenir">A convenir</option>
            </Select>
          </Field>
          <Alert tone="info">
            El estudiante verá tu nombre, reputación y la oferta asociada. Tus datos de contacto también
            permanecen ocultos hasta que acepte.
          </Alert>
        </div>
      </Modal>

      <PhotoLightbox
        fileId={data.photoFileId}
        name={`${data.firstName} ${data.lastNameInitial}`}
        open={photoOpen}
        onOpenChange={setPhotoOpen}
      />
    </div>
  )
}
