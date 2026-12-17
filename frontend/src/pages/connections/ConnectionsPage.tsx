import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  ArrowRight,
  CalendarClock,
  Check,
  Handshake,
  History,
  Inbox,
  X,
} from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dateShort, relative } from '@/lib/format'
import type {
  ConnectionListItem,
  ConnectionStatus,
  PagedResult,
  Proposal,
} from '@/lib/types'
import {
  Avatar,
  Badge,
  Button,
  Card,
  EmptyState,
  PageLoader,
  Pagination,
  RatingStars,
  SectionHeader,
} from '@/components/ui'
import {
  ConnectionStatusBadge,
  ProfilePhoto,
  TagsList,
} from '@/components/domain'
import { useConfirmDialog } from '@/components/ConfirmDialog'

type ConnectionTab = 'Todas' | 'EnCurso' | 'Finalizado' | 'SinRespuesta'
type TabValue = ConnectionTab | 'Pendiente'

const connectionTabs: { value: ConnectionTab; label: string }[] = [
  { value: 'Todas', label: 'Todas' },
  { value: 'EnCurso', label: 'En curso' },
  { value: 'Finalizado', label: 'Concretadas' },
  { value: 'SinRespuesta', label: 'Sin respuesta' },
]

export function ConnectionsPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const [tab, setTab] = useState<TabValue>(() =>
    params.get('tab') === 'Pendiente' ? 'Pendiente' : 'Todas',
  )
  const [page, setPage] = useState(1)
  const initialized = useRef(false)
  const isStudent = user?.role === 'Estudiante'
  const { confirm, dialog } = useConfirmDialog()

  const connections = useQuery({
    queryKey: ['connections', page, tab],
    queryFn: async () =>
      (
        await api.get<PagedResult<ConnectionListItem>>('/connections', {
          params: { page, pageSize: 10 },
        })
      ).data,
  })

  const proposals = useQuery({
    queryKey: ['proposals'],
    queryFn: async () => (await api.get<Proposal[]>('/proposals')).data,
  })

  const pendingProposals = (proposals.data ?? []).filter((item) => item.status === 'Pendiente')

  useEffect(() => {
    if (initialized.current || proposals.isLoading) return
    initialized.current = true
    if (!params.get('tab') && pendingProposals.length > 0) setTab('Pendiente')
  }, [params, pendingProposals.length, proposals.isLoading])

  useEffect(() => {
    const hasPendingParam = params.get('tab') === 'Pendiente'
    if (tab === 'Pendiente' && !hasPendingParam) {
      const next = new URLSearchParams(params)
      next.set('tab', 'Pendiente')
      setParams(next, { replace: true })
    } else if (tab !== 'Pendiente' && hasPendingParam) {
      const next = new URLSearchParams(params)
      next.delete('tab')
      setParams(next, { replace: true })
    }
  }, [params, setParams, tab])

  const accept = useMutation({
    mutationFn: async (id: string) => (await api.post(`/proposals/${id}/accept`)).data,
    onSuccess: (connection: { id: string }) => {
      toast.success('Conexión aceptada. El empleador ya puede ver tus datos de contacto.')
      void queryClient.invalidateQueries({ queryKey: ['proposals'] })
      void queryClient.invalidateQueries({ queryKey: ['connections'] })
      navigate(`/conexiones/${connection.id}`)
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  const reject = useMutation({
    mutationFn: async (id: string) => api.post(`/proposals/${id}/reject`),
    onSuccess: () => {
      toast.success('Propuesta rechazada.')
      void queryClient.invalidateQueries({ queryKey: ['proposals'] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  if (connections.isLoading) return <PageLoader />
  if (tab === 'Pendiente' && proposals.isLoading) return <PageLoader />

  const all = connections.data?.items ?? []
  const filtered = tab === 'Todas' ? all : all.filter((item) => item.status === (tab as ConnectionStatus))
  const active = all.filter((item) => item.status === 'EnCurso').length
  const finished = all.filter((item) => item.status === 'Finalizado').length
  const missed = all.filter((item) => item.status === 'SinRespuesta').length

  const counts: Record<ConnectionTab, number> = {
    Todas: all.length,
    EnCurso: active,
    Finalizado: finished,
    SinRespuesta: missed,
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Seguimiento"
        title="Conexiones"
        description="Cada conexión tiene plazos para confirmar contacto, acuerdo y evaluación. Mantente al día para no bloquear nuevas oportunidades."
      />

      <div className="grid gap-4 sm:grid-cols-3">
        {[
          ['En curso', active, 'bg-info-soft text-info'],
          ['Concretadas', finished, 'bg-success-soft text-success'],
          ['Sin respuesta', missed, 'bg-accent-soft text-[#8a5c07]'],
        ].map(([label, value, tone]) => (
          <Card key={String(label)} className="flex items-center gap-4 p-5">
            <span className={`flex h-11 w-11 items-center justify-center rounded-2xl ${tone}`}>
              <Handshake className="h-5 w-5" />
            </span>
            <div>
              <p className="font-display text-2xl font-bold text-ink">{value as number}</p>
              <p className="text-xs text-muted">{label as string}</p>
            </div>
          </Card>
        ))}
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap gap-1 rounded-full border border-line bg-surface p-1">
          {connectionTabs.map((item) => (
            <button
              key={item.value}
              type="button"
              onClick={() => {
                setTab(item.value)
                setPage(1)
              }}
              className={cn(
                'rounded-full px-4 py-2 text-sm font-semibold transition',
                tab === item.value
                  ? 'bg-ink text-white shadow-sm'
                  : 'text-muted hover:bg-paper-2 hover:text-ink',
              )}
            >
              {item.label}
              <span
                className={cn(
                  'ml-1.5 text-xs',
                  tab === item.value ? 'text-white/70' : 'text-muted',
                )}
              >
                {counts[item.value]}
              </span>
            </button>
          ))}
        </div>

        <button
          type="button"
          onClick={() => {
            setTab('Pendiente')
            setPage(1)
          }}
          className={cn(
            'inline-flex items-center gap-2 rounded-full border px-4 py-2 text-sm font-semibold transition',
            tab === 'Pendiente'
              ? 'border-primary bg-primary text-white'
              : 'border-line bg-surface text-ink-soft hover:border-primary/40 hover:bg-primary-soft/40',
          )}
        >
          <Inbox className="h-4 w-4" />
          Pendientes
          <span
            className={cn(
              'rounded-full px-1.5 text-xs',
              tab === 'Pendiente' ? 'bg-white/20 text-white' : 'bg-paper-2 text-muted',
            )}
          >
            {pendingProposals.length}
          </span>
        </button>
      </div>

      {tab === 'Pendiente' ? (
        <div className="space-y-3">
          {!pendingProposals.length && (
            <EmptyState
              icon={<Inbox className="h-6 w-6" />}
              title={isStudent ? 'No tienes propuestas pendientes' : 'No tienes invitaciones pendientes'}
              description={
                isStudent
                  ? 'Cuando un empleador se interese en tu perfil, aparecerá aquí.'
                  : 'Busca estudiantes y envíales una propuesta directa.'
              }
              action={
                <Link
                  to={isStudent ? '/ofertas' : '/estudiantes'}
                  className="inline-flex h-11 items-center gap-2 rounded-full bg-primary px-5 text-sm font-semibold text-white"
                >
                  {isStudent ? 'Explorar ofertas' : 'Buscar estudiantes'}
                  <ArrowRight className="h-4 w-4" />
                </Link>
              }
            />
          )}

          {pendingProposals.map((proposal) => (
            <PendingProposalCard
              key={proposal.id}
              proposal={proposal}
              isStudent={isStudent}
              accepting={accept.isPending}
              rejecting={reject.isPending}
              onAccept={() =>
                confirm({
                  title: 'Aceptar propuesta',
                  description:
                    'Se creará una conexión y el empleador podrá ver tus datos de contacto. ¿Deseas continuar?',
                  confirmLabel: 'Aceptar y compartir datos',
                  onConfirm: () => accept.mutate(proposal.id),
                })
              }
              onReject={() =>
                confirm({
                  title: 'Rechazar propuesta',
                  description: 'La propuesta quedará rechazada y no se creará ninguna conexión.',
                  confirmLabel: 'Rechazar',
                  tone: 'danger',
                  onConfirm: () => reject.mutate(proposal.id),
                })
              }
            />
          ))}
        </div>
      ) : (
        <>
          {!filtered.length && (
            <EmptyState
              icon={<CalendarClock className="h-6 w-6" />}
              title="No hay conexiones en esta categoría"
              description="Las conexiones se crean cuando aceptas una propuesta o cuando un estudiante acepta la tuya."
              action={
                <Link
                  to="/ofertas"
                  className="inline-flex h-11 items-center gap-2 rounded-full bg-primary px-5 text-sm font-semibold text-white"
                >
                  Explorar ofertas <ArrowRight className="h-4 w-4" />
                </Link>
              }
            />
          )}

          <div className="space-y-3">
            {filtered.map((connection) => (
              <Link key={connection.id} to={`/conexiones/${connection.id}`} className="block">
                <Card className="p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft">
                  <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                    <div className="flex min-w-0 items-center gap-4">
                      <ProfilePhoto
                        fileId={isStudent ? null : connection.student.photoFileId}
                        name={connection.counterpartDisplayName}
                        size="lg"
                      />
                      <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-2">
                          <p className="font-display text-lg font-semibold text-ink">
                            {connection.counterpartDisplayName}
                          </p>
                          <ConnectionStatusBadge status={connection.status} />
                          {connection.bothRated && <Badge tone="success">Ambas evaluaciones</Badge>}
                        </div>
                        <p className="mt-0.5 truncate text-sm text-muted">
                          {connection.offerTitle ?? 'Selección directa'}
                        </p>
                        <div className="mt-1 flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-muted">
                          <span className="inline-flex items-center gap-1">
                            <History className="h-3 w-3" /> Aceptada {relative(connection.acceptedAt)}
                          </span>
                          {connection.deadlineAt && connection.status === 'EnCurso' && (
                            <span className="inline-flex items-center gap-1 font-semibold text-[#8a5c07]">
                              <CalendarClock className="h-3 w-3" /> Plazo:{' '}
                              {dateShort(connection.deadlineAt)}
                            </span>
                          )}
                          {connection.lastEvent && <span>{connection.lastEvent}</span>}
                        </div>
                      </div>
                    </div>
                    <div className="flex shrink-0 items-center gap-2 text-xs font-semibold text-primary">
                      Ver detalle <ArrowRight className="h-3.5 w-3.5" />
                    </div>
                  </div>
                </Card>
              </Link>
            ))}
          </div>

          <Pagination
            page={connections.data?.page ?? 1}
            totalPages={connections.data?.totalPages ?? 1}
            onChange={setPage}
          />
        </>
      )}

      {dialog}
    </div>
  )
}

function PendingProposalCard({
  proposal,
  isStudent,
  accepting,
  rejecting,
  onAccept,
  onReject,
}: {
  proposal: Proposal
  isStudent: boolean
  accepting: boolean
  rejecting: boolean
  onAccept: () => void
  onReject: () => void
}) {
  const counterpartName = isStudent
    ? proposal.employer.displayName
    : `${proposal.student.firstName} ${proposal.student.lastNameInitial}`
  const reputation = isStudent ? proposal.employer.reputation : proposal.student.reputation
  const subtitle = isStudent
    ? `${proposal.employer.type === 'Empresa' ? 'Empresa' : 'Persona natural'}${
        proposal.employer.commune ? ` · ${proposal.employer.commune}` : ''
      }`
    : `${proposal.student.career} · ${proposal.student.institution}`
  const target = isStudent
    ? `/reputacion/${proposal.employer.id}`
    : `/estudiantes/${proposal.student.id}`

  return (
    <Card
      to={target}
      linkLabel={`Ver perfil de ${counterpartName}`}
      className="p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
    >
      <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
        <div className="flex min-w-0 flex-1 gap-4">
          <Avatar name={counterpartName} size="lg" />
          <div className="min-w-0 flex-1">
            <div className="flex flex-wrap items-center gap-2">
              <p className="font-display text-lg font-semibold text-ink">{counterpartName}</p>
              {proposal.origin === 'InteresDirecto' && (
                <Badge tone="primary">Invitación directa</Badge>
              )}
            </div>
            <p className="text-xs text-muted">{subtitle}</p>
            <div className="mt-2 flex flex-wrap items-center gap-3 text-xs text-muted">
              <RatingStars value={reputation.average} />
              <span>{reputation.count} evaluaciones</span>
              <span>
                {isStudent ? 'Recibida' : 'Enviada'} {relative(proposal.createdAt)}
              </span>
            </div>
            {proposal.offerTitle && (
              <p className="mt-2 inline-flex items-center gap-1.5 rounded-full bg-paper px-3 py-1 text-xs font-semibold text-ink-soft">
                <Handshake className="h-3.5 w-3.5" /> {proposal.offerTitle}
              </p>
            )}
            {proposal.estimatedContactTime && (
              <p className="mt-2 text-xs text-muted">
                Tiempo para contactar tras la aceptación:{' '}
                <strong className="text-ink-soft">{proposal.estimatedContactTime}</strong>
              </p>
            )}
            <div className="mt-3">
              <TagsList reputation={reputation} limit={4} />
            </div>
          </div>
        </div>

        {isStudent && (
          <div className="relative z-10 flex shrink-0 flex-wrap gap-2 lg:flex-col">
            <Button size="sm" loading={accepting} onClick={onAccept}>
              <Check className="h-4 w-4" /> Aceptar
            </Button>
            <Button variant="outline" size="sm" loading={rejecting} onClick={onReject}>
              <X className="h-4 w-4" /> Rechazar
            </Button>
          </div>
        )}
      </div>
    </Card>
  )
}
