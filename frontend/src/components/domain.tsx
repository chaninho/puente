import { useQuery } from '@tanstack/react-query'
import { CalendarDays, Clock3, MapPin, Star, Tag as TagIcon } from 'lucide-react'
import { Alert, Avatar, Badge, Card, Modal, RatingStars } from '@/components/ui'
import { api } from '@/lib/api'
import { cn } from '@/lib/cn'
import {
  connectionStatusLabel,
  dateShort,
  dayShort,
  money,
  offerStatusLabel,
  offerTypeLabel,
  proposalStatusLabel,
  tagTypeLabel,
  timeRange,
} from '@/lib/format'
import type {
  ApplicationStatus,
  AvailabilityItem,
  ConnectionStatus,
  OfferListItem,
  OfferStatus,
  ProposalStatus,
  Reputation,
  StudentPublic,
} from '@/lib/types'

export function StudentVerificationNotice({ className }: { className?: string }) {
  return (
    <Alert
      tone="info"
      title="Verificación de la condición de estudiante"
      className={className}
    >
      Como empleador, eres responsable de verificar que la persona sea estudiante regular.
      Revisa el certificado, valida su folio o código con la institución y solicita el carnet
      de identidad antes de concretar el trabajo. Puente facilita estos antecedentes, pero no
      reemplaza esta verificación.
    </Alert>
  )
}

export function ConnectionStatusBadge({ status }: { status: ConnectionStatus }) {
  const tone =
    status === 'EnCurso' ? 'info' : status === 'Finalizado' ? 'success' : 'warn'
  return <Badge tone={tone}>{connectionStatusLabel[status]}</Badge>
}

export function OfferStatusBadge({ status }: { status: OfferStatus }) {
  return <Badge tone={status === 'Abierta' ? 'success' : 'neutral'}>{offerStatusLabel[status]}</Badge>
}

export function ProposalStatusBadge({ status }: { status: ProposalStatus }) {
  const tone =
    status === 'Pendiente'
      ? 'warn'
      : status === 'Aceptada'
        ? 'success'
        : status === 'Rechazada'
          ? 'danger'
          : 'neutral'
  return <Badge tone={tone}>{proposalStatusLabel[status]}</Badge>
}

export function ApplicationStatusBadge({ status }: { status: ApplicationStatus }) {
  const map: Record<ApplicationStatus, { tone: 'warn' | 'success' | 'danger' | 'neutral'; label: string }> = {
    Pendiente: { tone: 'warn', label: 'Pendiente' },
    Aceptada: { tone: 'success', label: 'Aceptada' },
    Rechazada: { tone: 'danger', label: 'Rechazada' },
    Cancelada: { tone: 'neutral', label: 'Cancelada' },
  }
  const item = map[status]
  return <Badge tone={item.tone}>{item.label}</Badge>
}

export function AvailabilityList({
  items,
  compact = false,
}: {
  items: AvailabilityItem[]
  compact?: boolean
}) {
  if (!items.length) {
    return <p className="text-xs text-muted">Sin disponibilidad declarada.</p>
  }
  return (
    <div className={cn('flex flex-wrap gap-1.5', compact && 'gap-1')}>
      {items.map((item, index) => (
        <span
          key={`${item.dayOfWeek}-${item.startTime}-${index}`}
          className="inline-flex items-center gap-1 rounded-full bg-paper-2 px-2.5 py-1 text-[11px] font-semibold text-ink-soft"
        >
          <Clock3 className="h-3 w-3 text-muted" />
          {dayShort[item.dayOfWeek - 1]} {timeRange(item.startTime, item.endTime)}
        </span>
      ))}
    </div>
  )
}

export function TagsList({ reputation, limit }: { reputation: Reputation; limit?: number }) {
  const tags = limit ? reputation.tags.slice(0, limit) : reputation.tags
  if (!tags.length) return <p className="text-xs text-muted">Aún no hay etiquetas.</p>
  return (
    <div className="flex flex-wrap gap-1.5">
      {tags.map((tag) => (
        <span
          key={tag.tagId}
          className={cn(
            'inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold',
            tag.type === 'Positiva'
              ? 'bg-success-soft text-success'
              : tag.type === 'Negativa'
                ? 'bg-danger-soft text-danger'
                : 'bg-paper-2 text-ink-soft',
          )}
          title={tagTypeLabel[tag.type]}
        >
          <TagIcon className="h-3 w-3" /> {tag.text}
          <span className="opacity-60">×{tag.count}</span>
        </span>
      ))}
    </div>
  )
}

export function ReputationBlock({ reputation }: { reputation: Reputation }) {
  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-4">
        <div className="flex items-baseline gap-1.5">
          <span className="font-display text-3xl font-bold text-ink">
            {reputation.average != null ? reputation.average.toFixed(1) : '—'}
          </span>
          <Star className="h-5 w-5 fill-accent text-accent" />
        </div>
        <p className="text-xs text-muted">
          {reputation.count === 0
            ? 'Sin evaluaciones todavía'
            : `${reputation.count} ${reputation.count === 1 ? 'evaluación' : 'evaluaciones'}`}
        </p>
        {reputation.negativeTagCount > 0 && (
          <Badge tone="danger">{reputation.negativeTagCount} etiquetas negativas</Badge>
        )}
      </div>
      <TagsList reputation={reputation} />
    </div>
  )
}

export function OfferCard({ offer, compact = false }: { offer: OfferListItem; compact?: boolean }) {
  return (
    <Card
      to={`/ofertas/${offer.id}`}
      linkLabel={`Ver oferta ${offer.title}`}
      className="group flex h-full flex-col p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
    >
      <div className="flex items-start justify-between gap-3">
        <div className="flex flex-wrap items-center gap-1.5">
          <Badge tone={offer.type === 'Puntual' ? 'info' : 'primary'}>{offerTypeLabel[offer.type]}</Badge>
          {offer.isScheduleFlexible && <Badge tone="warn">Horario flexible</Badge>}
          {offer.availabilityMatch && !offer.isScheduleFlexible && (
            <Badge tone="success">Horario compatible</Badge>
          )}
          {offer.hasApplied && (
            <Badge
              tone={
                offer.myApplicationStatus === 'Rechazada'
                  ? 'danger'
                  : offer.myApplicationStatus === 'Aceptada'
                    ? 'success'
                    : 'neutral'
              }
            >
              {offer.myApplicationStatus === 'Rechazada'
                ? 'Postulación rechazada'
                : offer.myApplicationStatus === 'Aceptada'
                  ? 'Postulación aceptada'
                  : 'Ya postulaste'}
            </Badge>
          )}
        </div>
        {offer.status === 'Cerrada' && <OfferStatusBadge status={offer.status} />}
      </div>
      <div className="mt-3 block">
        <h3 className="line-clamp-2 font-display text-lg font-semibold leading-snug text-ink transition group-hover:text-primary">
          {offer.title}
        </h3>
      </div>
      {!compact && (
        <p className="mt-2 line-clamp-2 text-sm leading-relaxed text-muted">{offer.description}</p>
      )}
      <div className="mt-3 flex flex-wrap items-center gap-x-3 gap-y-1.5 text-xs text-muted">
        <span className="inline-flex items-center gap-1">
          <MapPin className="h-3.5 w-3.5" /> {offer.commune.name}
        </span>
        <span className="inline-flex items-center gap-1">
          <CalendarDays className="h-3.5 w-3.5" /> {offer.employer.displayName}
        </span>
        <span>{dateShort(offer.createdAt)}</span>
      </div>
      <div className="mt-auto flex items-end justify-between gap-3 border-t border-line pt-4">
        <p className="font-display text-lg font-bold text-ink">{money(offer.amount, offer.paymentUnit)}</p>
        <span className="text-xs text-muted">
          {offer.applicationCount} {offer.applicationCount === 1 ? 'postulante' : 'postulantes'}
        </span>
      </div>
    </Card>
  )
}

export function StudentCard({ student }: { student: StudentPublic }) {
  return (
    <Card
      to={`/estudiantes/${student.id}`}
      linkLabel={`Ver perfil de ${student.firstName} ${student.lastNameInitial}`}
      className="flex h-full flex-col p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
    >
      <div className="flex items-start gap-3">
        <ProfilePhoto
          fileId={student.photoFileId}
          name={student.firstName + ' ' + student.lastNameInitial}
          size="lg"
        />
        <div className="min-w-0 flex-1">
          <p className="font-display text-base font-semibold text-ink">
            {student.firstName} {student.lastNameInitial}
          </p>
          <p className="truncate text-xs text-muted">{student.career}</p>
          <p className="truncate text-[11px] text-muted">{student.institution}</p>
        </div>
        <RatingStars value={student.reputation.average} />
      </div>
      <div className="mt-4 flex flex-wrap gap-1.5">
        {student.categories.slice(0, 3).map((category) => (
          <Badge key={category.id} tone="neutral">
            {category.name}
          </Badge>
        ))}
        {student.recentlyActive && <Badge tone="success">Activo recientemente</Badge>}
      </div>
      <div className="mt-4">
        <p className="mb-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted">Disponibilidad</p>
        <AvailabilityList items={student.availabilities} compact />
      </div>
      <div className="mt-auto flex items-center justify-between pt-4">
        <span className="inline-flex items-center gap-1 text-xs text-muted">
          <MapPin className="h-3.5 w-3.5" /> {student.commune ?? 'Sin comuna'}
        </span>
        <span className="text-xs font-semibold text-primary">Ver perfil →</span>
      </div>
    </Card>
  )
}

export function ProfilePhoto({
  fileId,
  name,
  size = 'xl',
  onClick,
}: {
  fileId: string | null
  name: string
  size?: 'lg' | 'xl'
  onClick?: () => void
}) {
  const { data } = useQuery({
    queryKey: ['file-url', fileId],
    enabled: !!fileId,
    staleTime: 5 * 60_000,
    queryFn: async () => {
      const response = await api.get(`/files/${fileId}`, { responseType: 'blob' })
      return URL.createObjectURL(response.data as Blob)
    },
  })

  if (!fileId || !data) return <Avatar name={name} size={size} className="rounded-3xl" />

  const image = (
    <img
      src={data}
      alt={`Foto de ${name}`}
      className={cn(
        'shrink-0 rounded-3xl object-cover',
        size === 'xl' ? 'h-24 w-24' : 'h-16 w-16',
      )}
    />
  )

  if (!onClick) return image

  return (
    <button
      type="button"
      onClick={onClick}
      className="shrink-0 cursor-zoom-in rounded-3xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
      aria-label={`Ver foto de ${name}`}
    >
      {image}
    </button>
  )
}

export function PhotoLightbox({
  fileId,
  name,
  open,
  onOpenChange,
}: {
  fileId: string | null
  name: string
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const { data } = useQuery({
    queryKey: ['file-url', fileId],
    enabled: open && !!fileId,
    staleTime: 5 * 60_000,
    queryFn: async () => {
      const response = await api.get(`/files/${fileId}`, { responseType: 'blob' })
      return URL.createObjectURL(response.data as Blob)
    },
  })

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title={name}
      description="Foto de perfil"
    >
      {data ? (
        <img
          src={data}
          alt={`Foto de ${name}`}
          className="max-h-[70vh] w-full rounded-2xl bg-paper object-contain"
        />
      ) : (
        <div className="flex h-64 items-center justify-center text-sm text-muted">
          Cargando foto…
        </div>
      )}
    </Modal>
  )
}
