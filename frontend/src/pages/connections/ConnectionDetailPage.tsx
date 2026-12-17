import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  ArrowLeft,
  Check,
  CheckCircle2,
  Clock3,
  Download,
  Handshake,
  Mail,
  Phone,
  ShieldCheck,
  Star,
  UserRound,
  X,
} from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError, openAuthenticatedFile } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dateLong, dateShort, dateTime, tagTypeLabel } from '@/lib/format'
import type {
  ConnectionDetail,
  MyRating,
  Tag,
  TagTargetRole,
  TagType,
} from '@/lib/types'
import {
  Alert,
  Avatar,
  Badge,
  Button,
  Card,
  Field,
  Modal,
  PageLoader,
  RatingStars,
  Select,
  Textarea,
} from '@/components/ui'
import {
  ConnectionStatusBadge,
  ProfilePhoto,
  ReputationBlock,
  StudentVerificationNotice,
} from '@/components/domain'
import { useConfirmDialog } from '@/components/ConfirmDialog'

export function ConnectionDetailPage() {
  const { id = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [ratingOpen, setRatingOpen] = useState(false)
  const [tagId, setTagId] = useState('')
  const [tagType, setTagType] = useState<TagType | ''>('')
  const [score, setScore] = useState<number>(5)
  const [comments, setComments] = useState('')
  const { confirm, dialog } = useConfirmDialog()

  const detail = useQuery({
    queryKey: ['connection', id],
    queryFn: async () => (await api.get<ConnectionDetail>(`/connections/${id}`)).data,
    enabled: !!id,
  })

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ['connection', id] })
    void queryClient.invalidateQueries({ queryKey: ['connections'] })
    void queryClient.invalidateQueries({ queryKey: ['gate'] })
  }

  const contacted = useMutation({
    mutationFn: async (value: boolean) =>
      (await api.post<ConnectionDetail>(`/connections/${id}/contacted`, { contacted: value })).data,
    onSuccess: (data) => {
      toast.success(
        data.studentContacted
          ? 'Gracias por confirmar. El empleador deberá indicar si hubo acuerdo.'
          : 'Registramos que no fuiste contactado. La conexión quedó concretada.',
      )
      invalidate()
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const agreement = useMutation({
    mutationFn: async (value: boolean) =>
      (await api.post<ConnectionDetail>(`/connections/${id}/agreement`, { agreement: value })).data,
    onSuccess: (data) => {
      toast.success(
        data.employerAgreement
          ? 'Acuerdo confirmado. La evaluación se habilitará según el plazo.'
          : 'Registramos que no hubo acuerdo. La conexión quedó concretada.',
      )
      invalidate()
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const rate = useMutation({
    mutationFn: async () =>
      (
        await api.put<ConnectionDetail>(`/connections/${id}/rating`, {
          tagId,
          score: detail.data?.studentContacted === false ? null : score,
        })
      ).data,
    onSuccess: () => {
      toast.success('Evaluación registrada. Gracias por aportar a la comunidad.')
      setRatingOpen(false)
      invalidate()
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  if (detail.isLoading) return <PageLoader />
  if (detail.isError || !detail.data) {
    return (
      <div className="space-y-4">
        <Alert tone="danger" title="No pudimos abrir esta conexión">
          Puede que no exista o que no tengas acceso a ella.
        </Alert>
        <Button variant="outline" onClick={() => navigate('/conexiones')}>
          <ArrowLeft className="h-4 w-4" /> Volver a conexiones
        </Button>
      </div>
    )
  }

  const data = detail.data
  const isStudent = user?.role === 'Estudiante'
  const counterpartName = isStudent ? data.employer.displayName : `${data.student.firstName} ${data.student.lastNameInitial}`
  const counterpartReputation = isStudent ? data.employer.reputation : data.student.reputation
  const counterpartId = isStudent ? data.employer.id : data.student.id
  const noContact = data.studentContacted === false
  const ratingTargetRole: TagTargetRole = isStudent ? 'Empleador' : 'Estudiante'

  const canRate = data.permissions.canRate

  return (
    <div className="space-y-6">
      <button
        type="button"
        onClick={() => navigate('/conexiones')}
        className="inline-flex items-center gap-2 text-sm font-semibold text-muted transition hover:text-ink"
      >
        <ArrowLeft className="h-4 w-4" /> Volver a conexiones
      </button>

      {data.permissions.gateMessage && (
        <Alert tone="warn" title="Tienes una acción pendiente">
          {data.permissions.gateMessage}
        </Alert>
      )}

      <Card className="overflow-hidden">
        <div className="flex flex-col gap-4 bg-gradient-to-br from-primary to-primary-dark p-6 text-white sm:flex-row sm:items-center sm:justify-between">
          <div className="flex items-center gap-4">
            <Avatar name={counterpartName} size="xl" className="bg-white/15" />
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <h1 className="font-display text-2xl font-semibold">{counterpartName}</h1>
                <ConnectionStatusBadge status={data.status} />
              </div>
              <p className="mt-1 text-sm text-white/70">
                {isStudent
                  ? data.employer.type === 'Empresa'
                    ? 'Empresa'
                    : 'Persona natural'
                  : `${data.student.career} · ${data.student.institution}`}
              </p>
              <div className="mt-1 flex items-center gap-2 text-white/80">
                <RatingStars value={counterpartReputation.average} className="text-white" />
                <span className="text-xs">{counterpartReputation.count} evaluaciones</span>
              </div>
            </div>
          </div>
          <div className="flex flex-wrap gap-2">
            <Link
              to={`/reputacion/${counterpartId}`}
              className="inline-flex items-center gap-2 rounded-full border border-white/25 px-4 py-2 text-xs font-semibold text-white transition hover:bg-white/10"
            >
              <Star className="h-3.5 w-3.5" /> Ver reputación
            </Link>
            {data.offerId && (
              <Link
                to={`/ofertas/${data.offerId}`}
                className="inline-flex items-center gap-2 rounded-full bg-white px-4 py-2 text-xs font-semibold text-primary-dark transition hover:bg-accent"
              >
                <Handshake className="h-3.5 w-3.5" /> {data.offerTitle ?? 'Ver oferta'}
              </Link>
            )}
          </div>
        </div>

        <div className="grid gap-4 p-6 sm:grid-cols-3">
          <SummaryItem label="Modalidad" value={data.modality === 'Oferta' ? 'Postulación a oferta' : 'Selección directa'} />
          <SummaryItem label="Aceptada el" value={dateLong(data.acceptedAt)} />
          <SummaryItem
            label="Plazo actual"
            value={data.deadlineAt ? dateShort(data.deadlineAt) : 'Sin plazo activo'}
            highlight={data.status === 'EnCurso'}
          />
        </div>
      </Card>

      <div className="grid gap-6 lg:grid-cols-[1.4fr_0.9fr]">
        <div className="space-y-6">
          {isStudent && data.status === 'EnCurso' && data.studentContacted == null && (
            <Card className="p-5 sm:p-6">
              <h2 className="font-display text-lg font-semibold text-ink">¿El empleador te contactó?</h2>
              <p className="mt-1 text-sm text-muted">
                Confirma si recibiste contacto real. Si indicas que no, la conexión se cierra y
                puedes registrar una etiqueta sobre la experiencia.
              </p>
              {!data.permissions.canRespondContact && data.contactResponseAvailableAt && (
                <Alert tone="info" title="Aún no puedes responder" className="mt-4">
                  {data.modality === 'Oferta'
                    ? 'El plazo de contacto se calcula según la fecha de inicio del trabajo o el tiempo configurado.'
                    : data.estimatedContactTime
                      ? `El empleador indicó que te contactará dentro de «${data.estimatedContactTime}» desde que aceptaste la invitación.`
                      : 'Aplica el plazo de contacto configurado.'}{' '}
                  Podrás confirmar si te contactaron a partir del{' '}
                  {dateLong(data.contactResponseAvailableAt)}.
                </Alert>
              )}
              <div className="mt-4 flex flex-wrap gap-2">
                <Button
                  loading={contacted.isPending}
                  disabled={!data.permissions.canRespondContact}
                  onClick={() => contacted.mutate(true)}
                >
                  <Check className="h-4 w-4" /> Sí, me contactaron
                </Button>
                <Button
                  variant="outline"
                  loading={contacted.isPending}
                  disabled={!data.permissions.canRespondContact}
                  onClick={() =>
                    confirm({
                      title: 'Confirmar que no fuiste contactado',
                      description:
                        'La conexión se cerrará y solo podrás registrar una etiqueta, sin puntaje.',
                      confirmLabel: 'Sí, no fui contactado',
                      tone: 'danger',
                      onConfirm: () => contacted.mutate(false),
                    })
                  }
                >
                  <X className="h-4 w-4" /> No fui contactado
                </Button>
              </div>
            </Card>
          )}

          {!isStudent && data.permissions.canConfirmAgreement && (
            <Card className="p-5 sm:p-6">
              <h2 className="font-display text-lg font-semibold text-ink">¿Llegaron a un acuerdo?</h2>
              <p className="mt-1 text-sm text-muted">
                El estudiante confirmó que fue contactado. Indica si finalmente acordaron el trabajo.
                La evaluación mutua se habilita después del plazo correspondiente.
              </p>
              <div className="mt-4 flex flex-wrap gap-2">
                <Button
                  loading={agreement.isPending}
                  onClick={() => agreement.mutate(true)}
                >
                  <Check className="h-4 w-4" /> Sí, hubo acuerdo
                </Button>
                <Button
                  variant="outline"
                  loading={agreement.isPending}
                  onClick={() =>
                    confirm({
                      title: 'Confirmar que no hubo acuerdo',
                      description: 'La conexión se cerrará y no se habilitará la evaluación.',
                      confirmLabel: 'Sí, no hubo acuerdo',
                      tone: 'danger',
                      onConfirm: () => agreement.mutate(false),
                    })
                  }
                >
                  <X className="h-4 w-4" /> No hubo acuerdo
                </Button>
              </div>
            </Card>
          )}

          {canRate && (
            <Card className="flex flex-col gap-3 border-primary/30 bg-primary-soft/40 p-5 sm:flex-row sm:items-center sm:justify-between">
              <div>
                <h2 className="font-display text-lg font-semibold text-ink">
                  {data.myRating ? 'Actualiza tu evaluación' : 'Evalúa esta conexión'}
                </h2>
                <p className="mt-1 text-sm text-muted">
                  {noContact
                    ? 'Solo puedes dejar una etiqueta, sin puntaje.'
                    : 'Tu evaluación ayuda a que otros tomen mejores decisiones.'}
                </p>
              </div>
              <Button
                onClick={() => {
                  setTagId(data.myRating?.tagId ?? '')
                  setTagType(data.myRating?.tagType ?? '')
                  setScore(data.myRating?.score ?? 5)
                  setComments('')
                  setRatingOpen(true)
                }}
              >
                <Star className="h-4 w-4" /> {data.myRating ? 'Editar evaluación' : 'Calificar'}
              </Button>
            </Card>
          )}

          <Card className="p-5 sm:p-6">
            <h2 className="font-display text-lg font-semibold text-ink">Línea de tiempo</h2>
            <ol className="mt-5 space-y-5">
              <TimelineItem
                icon={<Handshake className="h-4 w-4" />}
                title="Propuesta aceptada y conexión creada"
                detail={dateTime(data.acceptedAt)}
                done
              />
              <TimelineItem
                icon={<Clock3 className="h-4 w-4" />}
                title="Confirmación de contacto"
                detail={
                  data.studentContacted == null
                    ? isStudent && data.contactResponseAvailableAt && !data.permissions.canRespondContact
                      ? `Podrás responder desde ${dateLong(data.contactResponseAvailableAt)}`
                      : isStudent
                        ? 'Pendiente de tu respuesta'
                        : 'Pendiente de respuesta del estudiante'
                    : data.studentContacted
                      ? `El estudiante confirmó contacto · ${dateTime(data.studentRespondedAt)}`
                      : `El estudiante indicó que no fue contactado · ${dateTime(data.studentRespondedAt)}`
                }
                done={data.studentContacted != null}
                tone={data.studentContacted === false ? 'danger' : undefined}
              />
              <TimelineItem
                icon={<CheckCircle2 className="h-4 w-4" />}
                title="Confirmación de acuerdo"
                detail={
                  data.employerAgreement == null
                    ? 'Pendiente'
                    : data.employerAgreement
                      ? `El empleador confirmó el acuerdo · ${dateTime(data.employerRespondedAt)}`
                      : `El empleador indicó que no hubo acuerdo · ${dateTime(data.employerRespondedAt)}`
                }
                done={data.employerAgreement != null}
                tone={data.employerAgreement === false ? 'danger' : undefined}
              />
              <TimelineItem
                icon={<Star className="h-4 w-4" />}
                title="Evaluación mutua"
                detail={
                  data.ratingAvailableAt
                    ? `Disponible desde ${dateLong(data.ratingAvailableAt)}`
                    : 'Se habilita cuando corresponde'
                }
                done={!!data.ratingAvailableAt}
                tone={data.ratingAvailableAt ? 'success' : undefined}
              />
              {data.finishedAt && (
                <TimelineItem
                  icon={<ShieldCheck className="h-4 w-4" />}
                  title="Conexión concretada"
                  detail={`${dateTime(data.finishedAt)}${
                    data.closeReason ? ` · ${closeReasonLabel(data.closeReason)}` : ''
                  }`}
                  done
                />
              )}
            </ol>
          </Card>
        </div>

        <aside className="space-y-5">
          {!isStudent && (
            <Card className="p-5">
              <h2 className="font-display text-base font-semibold text-ink">Datos de contacto revelados</h2>
              {data.studentContact ? (
                <div className="mt-4 space-y-3">
                  <div className="flex items-center gap-3">
                    <ProfilePhoto
                      fileId={data.studentContact.photoFileId}
                      name={data.studentContact.fullName}
                      size="lg"
                    />
                    <div>
                      <p className="text-xs font-semibold uppercase tracking-wide text-muted">
                        Estudiante
                      </p>
                      <p className="text-sm font-semibold text-ink">{data.studentContact.fullName}</p>
                    </div>
                  </div>
                  <ContactRow icon={<Mail className="h-4 w-4" />} value={data.studentContact.email} />
                  <ContactRow
                    icon={<Phone className="h-4 w-4" />}
                    value={data.studentContact.phone ?? 'No registrado'}
                  />
                  {data.studentContact.biography && (
                    <div>
                      <p className="text-xs font-semibold uppercase tracking-wide text-muted">Biografía</p>
                      <p className="mt-1 whitespace-pre-line text-sm text-ink-soft">
                        {data.studentContact.biography}
                      </p>
                    </div>
                  )}
                  <ContactRow
                    icon={<UserRound className="h-4 w-4" />}
                    value={data.studentContact.certificateFolio ?? 'Certificado sin folio declarado'}
                  />
                  {data.studentContact.certificateFileId && (
                    <Button
                      variant="outline"
                      size="sm"
                      className="w-full"
                      onClick={() =>
                        openAuthenticatedFile(data.studentContact!.certificateFileId!, 'certificado')
                      }
                    >
                      <Download className="h-4 w-4" /> Descargar certificado
                    </Button>
                  )}
                  <StudentVerificationNotice className="mt-2" />
                </div>
              ) : (
                <p className="mt-3 rounded-2xl bg-paper px-4 py-3 text-xs text-muted">
                  Los datos de contacto se revelan al aceptar la propuesta.
                </p>
              )}
            </Card>
          )}

          <Card className="p-5">
            <h2 className="font-display text-base font-semibold text-ink">Evaluaciones</h2>
            <div className="mt-4 space-y-4">
              <RatingSummary label="Tu evaluación" rating={data.myRating} />
              <RatingSummary
                label="Evaluación de la contraparte"
                rating={data.counterpartRating}
                hiddenMessage={
                  data.myRating && !data.counterpartRating
                    ? 'La verás cuando la contraparte evalúe.'
                    : data.counterpartRating
                      ? undefined
                      : 'Aún no hay evaluación.'
                }
              />
            </div>
          </Card>

          <Card className="p-5">
            <h2 className="font-display text-base font-semibold text-ink">Reputación de la contraparte</h2>
            <div className="mt-4">
              <ReputationBlock reputation={counterpartReputation} />
            </div>
          </Card>
        </aside>
      </div>

      {dialog}

      <RatingModal
        open={ratingOpen}
        onOpenChange={setRatingOpen}
        targetRole={ratingTargetRole}
        tagType={tagType}
        onTagTypeChange={(value) => {
          setTagType(value)
          setTagId('')
        }}
        tagId={tagId}
        onTagChange={setTagId}
        score={score}
        onScoreChange={setScore}
        allowScore={!noContact}
        comments={comments}
        onCommentsChange={setComments}
        loading={rate.isPending}
        onSubmit={() => rate.mutate()}
      />
    </div>
  )
}

function RatingModal({
  open,
  onOpenChange,
  targetRole,
  tagType,
  onTagTypeChange,
  tagId,
  onTagChange,
  score,
  onScoreChange,
  allowScore,
  comments,
  onCommentsChange,
  loading,
  onSubmit,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  targetRole: TagTargetRole
  tagType: TagType | ''
  onTagTypeChange: (value: TagType) => void
  tagId: string
  onTagChange: (value: string) => void
  score: number
  onScoreChange: (value: number) => void
  allowScore: boolean
  comments: string
  onCommentsChange: (value: string) => void
  loading: boolean
  onSubmit: () => void
}) {
  const tags = useQuery({
    queryKey: ['catalogs', 'etiquetas', targetRole],
    enabled: open,
    queryFn: async () =>
      (await api.get<Tag[]>('/catalogs/etiquetas', { params: { targetRole } })).data,
  })

  const availableTags = useMemo(
    () => (tags.data ?? []).filter((tag) => tag.type === tagType),
    [tags.data, tagType],
  )

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Evaluar la conexión"
      description={
        allowScore
          ? 'Puedes actualizar tu evaluación más adelante dentro de la ventana de calificación.'
          : 'En este caso solo registras una etiqueta.'
      }
      footer={
        <>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            Cancelar
          </Button>
          <Button loading={loading} disabled={!tagId} onClick={onSubmit}>
            Guardar evaluación
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        {allowScore && (
          <Field label="Puntaje" hint="1 es muy malo y 5 es excelente.">
            <div className="flex gap-2">
              {[1, 2, 3, 4, 5].map((value) => (
                <button
                  key={value}
                  type="button"
                  onClick={() => onScoreChange(value)}
                  className={cn(
                    'flex h-11 flex-1 items-center justify-center rounded-2xl border text-sm font-bold transition',
                    score === value
                      ? 'border-accent bg-accent text-ink'
                      : 'border-line bg-surface text-muted hover:border-accent/50',
                  )}
                >
                  {value}
                </button>
              ))}
            </div>
          </Field>
        )}

        <Field label="Tipo de etiqueta" hint="Primero elige si la experiencia fue positiva o negativa.">
          <div className="flex gap-2">
            {(['Positiva', 'Negativa'] as TagType[]).map((value) => (
              <button
                key={value}
                type="button"
                onClick={() => onTagTypeChange(value)}
                className={cn(
                  'flex h-11 flex-1 items-center justify-center rounded-2xl border text-sm font-bold transition',
                  tagType === value
                    ? value === 'Positiva'
                      ? 'border-primary bg-primary-soft text-primary-dark'
                      : 'border-danger bg-danger/10 text-danger'
                    : 'border-line bg-surface text-muted hover:border-primary/40',
                )}
              >
                {tagTypeLabel[value]}
              </button>
            ))}
          </div>
        </Field>

        <Field
          label="Etiqueta"
          hint={tagType ? 'Elige una sola etiqueta que resuma tu experiencia.' : 'Primero elige el tipo de etiqueta.'}
        >
          <Select
            value={tagId}
            disabled={!tagType}
            onChange={(event) => onTagChange(event.target.value)}
          >
            <option value="">{tagType ? 'Selecciona…' : 'Elige primero el tipo'}</option>
            {availableTags.map((tag) => (
              <option key={tag.id} value={tag.id}>
                {tag.text}
              </option>
            ))}
          </Select>
        </Field>

        <Field label="Comentario interno" hint="Opcional. No se publica en tu perfil.">
          <Textarea
            maxLength={500}
            className="min-h-20"
            value={comments}
            onChange={(event) => onCommentsChange(event.target.value)}
            placeholder="Detalles que ayuden a mejorar la experiencia…"
          />
        </Field>

        <Alert tone="info">
          Las etiquetas negativas reiteradas pueden activar advertencias o suspensión según los
          umbrales configurados por la administración.
        </Alert>
      </div>
    </Modal>
  )
}

function SummaryItem({
  label,
  value,
  highlight,
}: {
  label: string
  value: string
  highlight?: boolean
}) {
  return (
    <div className={cn('rounded-2xl p-4', highlight ? 'bg-accent-soft' : 'bg-paper')}>
      <p className="text-xs font-semibold uppercase tracking-wide text-muted">{label}</p>
      <p className="mt-1 text-sm font-semibold text-ink">{value}</p>
    </div>
  )
}

function TimelineItem({
  icon,
  title,
  detail,
  done,
  tone,
}: {
  icon: React.ReactNode
  title: string
  detail: string
  done?: boolean
  tone?: 'danger' | 'success'
}) {
  const toneClass =
    tone === 'danger'
      ? 'bg-danger-soft text-danger'
      : tone === 'success'
        ? 'bg-success-soft text-success'
        : done
          ? 'bg-primary-soft text-primary'
          : 'bg-paper-2 text-muted'

  return (
    <li className="flex gap-3">
      <span className={cn('mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-full', toneClass)}>
        {icon}
      </span>
      <div>
        <p className="text-sm font-semibold text-ink">{title}</p>
        <p className="mt-0.5 text-xs text-muted">{detail}</p>
      </div>
    </li>
  )
}

function ContactRow({ icon, value }: { icon: React.ReactNode; value: string }) {
  return (
    <div className="flex items-center gap-2 rounded-2xl bg-paper px-3 py-2 text-sm text-ink-soft">
      <span className="text-muted">{icon}</span>
      <span className="min-w-0 truncate">{value}</span>
    </div>
  )
}

function RatingSummary({
  label,
  rating,
  hiddenMessage,
}: {
  label: string
  rating: MyRating | null
  hiddenMessage?: string
}) {
  return (
    <div className="rounded-2xl border border-line p-3">
      <p className="text-[11px] font-semibold uppercase tracking-wide text-muted">{label}</p>
      {rating ? (
        <div className="mt-1.5 flex flex-wrap items-center gap-2">
          {rating.score != null ? (
            <Badge tone="success">
              <Star className="h-3 w-3" /> {rating.score}/5
            </Badge>
          ) : (
            <Badge tone="neutral">Sin puntaje</Badge>
          )}
          {rating.tagText && <Badge tone={rating.tagType === 'Negativa' ? 'danger' : 'primary'}>{rating.tagText}</Badge>}
          {rating.updatedAt && <span className="text-[11px] text-muted">{dateShort(rating.updatedAt)}</span>}
        </div>
      ) : (
        <p className="mt-1 text-xs text-muted">{hiddenMessage ?? 'Sin evaluación.'}</p>
      )}
    </div>
  )
}

function closeReasonLabel(reason: string) {
  const map: Record<string, string> = {
    no_contacto: 'cerrada: estudiante no contactado',
    sin_acuerdo: 'cerrada sin acuerdo',
    finalizado: 'conexión concretada',
    sin_respuesta: 'cerrada por falta de respuesta',
  }
  return map[reason] ?? reason
}
