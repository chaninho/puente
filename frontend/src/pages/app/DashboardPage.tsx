import { useQuery } from '@tanstack/react-query'
import {
  ArrowRight,
  BadgeCheck,
  BriefcaseBusiness,
  CalendarClock,
  CheckCircle2,
  CircleAlert,
  Clock3,
  FileText,
  Flag,
  GraduationCap,
  Handshake,
  Plus,
  Search,
  ShieldCheck,
  Sparkles,
  UsersRound,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth } from '@/context/AuthContext'
import { api } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dateShort, money, relative } from '@/lib/format'
import type {
  AdminStats,
  ApplicationSummary,
  ConnectionListItem,
  FlaggedAccount,
  GateStatus,
  OfferListItem,
  PagedResult,
  Proposal,
  StudentMe,
  EmployerMe,
} from '@/lib/types'
import { PageLoader, Badge, Card, RatingStars, Skeleton } from '@/components/ui'
import {
  ConnectionStatusBadge,
  ProposalStatusBadge,
  ProfilePhoto,
  StudentCard,
} from '@/components/domain'

export function DashboardPage() {
  const { user } = useAuth()
  if (!user) return null
  if (user.role === 'Estudiante') return <StudentDashboard />
  if (user.role === 'Empleador') return <EmployerDashboard />
  return <AdminDashboard />
}

function useGate(enabled: boolean) {
  return useQuery({
    queryKey: ['gate'],
    enabled,
    queryFn: async () => (await api.get<GateStatus>('/connections/gate')).data,
  })
}

function GateBanner({ gate }: { gate?: GateStatus }) {
  if (!gate?.message) return null
  const blocking = !gate.canAcceptConnections || !gate.canPublishOffers
  return (
    <div className="flex flex-col gap-3 rounded-3xl border border-accent/50 bg-accent-soft p-4 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex items-start gap-3">
        <CircleAlert className="mt-0.5 h-5 w-5 shrink-0 text-[#8a5c07]" />
        <div>
          <p className="text-sm font-semibold text-[#6d4908]">
            {blocking ? 'Acción pendiente' : 'Aviso'}
          </p>
          <p className="mt-0.5 text-sm text-[#7a5208]">{gate.message}</p>
        </div>
      </div>
      <Link
        to="/conexiones"
        className="inline-flex shrink-0 items-center gap-2 self-start rounded-full bg-[#8a5c07] px-4 py-2 text-xs font-semibold text-white transition hover:bg-[#6d4908] sm:self-auto"
      >
        Ir a conexiones <ArrowRight className="h-3.5 w-3.5" />
      </Link>
    </div>
  )
}

function StudentDashboard() {
  const { user } = useAuth()
  const gate = useGate(true)
  const me = useQuery({
    queryKey: ['student-me'],
    queryFn: async () => (await api.get<StudentMe>('/students/me')).data,
  })
  const proposals = useQuery({
    queryKey: ['proposals'],
    queryFn: async () => (await api.get<Proposal[]>('/proposals')).data,
  })
  const connections = useQuery({
    queryKey: ['connections', 1],
    queryFn: async () =>
      (await api.get<PagedResult<ConnectionListItem>>('/connections', { params: { page: 1, pageSize: 4 } }))
        .data,
  })
  const applications = useQuery({
    queryKey: ['applications-me'],
    queryFn: async () => (await api.get<ApplicationSummary[]>('/applications/me')).data,
  })
  const offers = useQuery({
    queryKey: ['dashboard-offers'],
    queryFn: async () =>
      (await api.get<PagedResult<OfferListItem>>('/offers', { params: { pageSize: 3 } })).data,
  })

  if (me.isLoading) return <PageLoader />

  const pendingProposals = proposals.data?.filter((item) => item.status === 'Pendiente') ?? []
  const activeConnections = connections.data?.items.filter((item) => item.status === 'EnCurso') ?? []
  const profile = me.data
  const checklist = [
    { label: 'Certificado de alumno regular', done: !!profile?.certificateFileId },
    { label: 'Foto de perfil', done: !!profile?.photoFileId },
    { label: 'Biografía y presentación', done: !!profile?.biography },
    { label: 'Disponibilidad declarada', done: (profile?.availabilities.length ?? 0) > 0 },
    { label: 'Habilidades o categorías', done: (profile?.categories.length ?? 0) > 0 },
  ]
  const completed = checklist.filter((item) => item.done).length

  return (
    <div className="space-y-7">
      <div className="flex flex-col gap-5 rounded-[2rem] bg-gradient-to-br from-primary via-primary to-primary-dark p-6 text-white sm:flex-row sm:items-center sm:justify-between sm:p-8">
        <div>
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-white/60">Hola, {user?.firstName}</p>
          <h1 className="mt-2 font-display text-3xl font-semibold tracking-tight sm:text-4xl">
            ¿Qué oportunidad buscas hoy?
          </h1>
          <p className="mt-2 max-w-xl text-sm text-white/75">
            Tienes {pendingProposals.length} propuestas pendientes y {activeConnections.length} conexiones
            en curso.
          </p>
          <div className="mt-5 flex flex-wrap gap-2">
            <Link
              to="/ofertas"
              className="inline-flex items-center gap-2 rounded-full bg-white px-5 py-2.5 text-sm font-semibold text-primary-dark transition hover:bg-accent"
            >
              <Search className="h-4 w-4" /> Explorar ofertas
            </Link>
            <Link
              to="/perfil"
              className="inline-flex items-center gap-2 rounded-full border border-white/30 px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-white/10"
            >
              Completar perfil
            </Link>
          </div>
        </div>
        <div className="flex items-center gap-4 rounded-2xl bg-white/10 p-4 backdrop-blur-sm">
          <div className="relative flex h-20 w-20 items-center justify-center rounded-full border-4 border-white/20">
            <span className="font-display text-2xl font-bold">{Math.round((completed / checklist.length) * 100)}%</span>
          </div>
          <div>
            <p className="text-sm font-semibold">Perfil completado</p>
            <p className="mt-1 text-xs text-white/70">
              {completed} de {checklist.length} pasos
            </p>
            <Link to="/perfil" className="mt-2 inline-flex items-center gap-1 text-xs font-semibold text-accent">
              Ver checklist <ArrowRight className="h-3 w-3" />
            </Link>
          </div>
        </div>
      </div>

      <GateBanner gate={gate.data} />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          icon={<Handshake className="h-5 w-5" />}
          label="Propuestas pendientes"
          value={pendingProposals.length}
          to="/conexiones?tab=Pendiente"
          tone="accent"
        />
        <StatCard
          icon={<CalendarClock className="h-5 w-5" />}
          label="Conexiones activas"
          value={activeConnections.length}
          to="/conexiones"
          tone="primary"
        />
        <StatCard
          icon={<BadgeCheck className="h-5 w-5" />}
          label="Postulaciones"
          value={applications.data?.length ?? 0}
          to="/postulaciones"
          tone="info"
        />
        <StatCard
          icon={<Sparkles className="h-5 w-5" />}
          label="Reputación"
          value={profile?.reputation.average?.toFixed(1) ?? '—'}
          hint={`${profile?.reputation.count ?? 0} evaluaciones`}
          to={`/reputacion/${user?.id}`}
          tone="success"
        />
      </div>

      <div className="grid gap-6 xl:grid-cols-[1.25fr_0.75fr]">
        <div className="space-y-6">
          <Card className="p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Propuestas pendientes</h2>
              <Link to="/conexiones?tab=Pendiente" className="text-xs font-semibold text-primary hover:underline">
                Ver todas
              </Link>
            </div>
            <div className="mt-4 space-y-3">
              {proposals.isLoading && <Skeleton className="h-20" />}
              {!proposals.isLoading && !pendingProposals.length && (
                <p className="rounded-2xl bg-paper px-4 py-8 text-center text-sm text-muted">
                  No tienes propuestas pendientes. ¡Postula a una oferta para que te conozcan!
                </p>
              )}
              {pendingProposals.slice(0, 3).map((proposal) => (
                <div
                  key={proposal.id}
                  className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-line p-3.5"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-ink">
                      {proposal.employer.displayName}
                    </p>
                    <p className="mt-0.5 truncate text-xs text-muted">
                      {proposal.offerTitle ?? 'Invitación directa'} · {relative(proposal.createdAt)}
                    </p>
                  </div>
                  <div className="flex items-center gap-2">
                    <ProposalStatusBadge status={proposal.status} />
                    <Link
                      to="/conexiones?tab=Pendiente"
                      className="rounded-full bg-ink px-3 py-1.5 text-xs font-semibold text-white hover:bg-ink-soft"
                    >
                      Revisar
                    </Link>
                  </div>
                </div>
              ))}
            </div>
          </Card>

          <div>
            <div className="mb-3 flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Ofertas para ti</h2>
              <Link to="/ofertas" className="text-xs font-semibold text-primary hover:underline">
                Ver todas
              </Link>
            </div>
            <div className="grid gap-4 md:grid-cols-2">
              {offers.isLoading && <Skeleton className="h-48" />}
              {offers.data?.items.slice(0, 2).map((offer) => (
                <Link
                  key={offer.id}
                  to={`/ofertas/${offer.id}`}
                  className="rounded-3xl border border-line bg-surface p-5 shadow-card transition hover:-translate-y-0.5 hover:border-primary/30"
                >
                  <Badge tone="info">{offer.categories[0]?.name ?? 'Sin habilidades'}</Badge>
                  <h3 className="mt-3 line-clamp-2 font-display text-lg font-semibold text-ink">
                    {offer.title}
                  </h3>
                  <p className="mt-1 text-xs text-muted">
                    {offer.commune.name} · {relative(offer.createdAt)}
                  </p>
                  <p className="mt-3 font-display text-base font-bold text-ink">
                    {money(offer.amount, offer.paymentUnit)}
                  </p>
                </Link>
              ))}
            </div>
          </div>
        </div>

        <div className="space-y-6">
          <Card className="p-5">
            <h2 className="font-display text-lg font-semibold text-ink">Completa tu perfil</h2>
            <p className="mt-1 text-xs text-muted">
              Los perfiles completos reciben hasta 3 veces más propuestas.
            </p>
            <ul className="mt-4 space-y-3">
              {checklist.map((item) => (
                <li key={item.label} className="flex items-start gap-2.5 text-sm">
                  {item.done ? (
                    <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-success" />
                  ) : (
                    <div className="mt-0.5 h-4 w-4 shrink-0 rounded-full border-2 border-line" />
                  )}
                  <span className={item.done ? 'text-muted line-through' : 'text-ink-soft'}>
                    {item.label}
                  </span>
                </li>
              ))}
            </ul>
            <Link
              to="/perfil"
              className="mt-5 inline-flex h-11 w-full items-center justify-center gap-2 rounded-full border border-line bg-surface px-5 text-sm font-semibold text-ink transition hover:border-primary/40 hover:bg-primary-soft/40"
            >
              <FileText className="h-4 w-4" /> Editar mi perfil
            </Link>
          </Card>

          <Card className="p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Conexiones recientes</h2>
              <Link to="/conexiones" className="text-xs font-semibold text-primary hover:underline">
                Ver todas
              </Link>
            </div>
            <div className="mt-4 space-y-3">
              {connections.data?.items.map((connection) => (
                <Link
                  key={connection.id}
                  to={`/conexiones/${connection.id}`}
                  className="flex items-center gap-3 rounded-2xl border border-line p-3 transition hover:border-primary/30"
                >
                  <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-primary-soft text-xs font-bold text-primary-dark">
                    {connection.counterpartInitials}
                  </span>
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-semibold text-ink">
                      {connection.counterpartDisplayName}
                    </p>
                    <p className="truncate text-[11px] text-muted">
                      {connection.offerTitle ?? 'Selección directa'}
                    </p>
                  </div>
                  <ConnectionStatusBadge status={connection.status} />
                </Link>
              ))}
              {!connections.data?.items.length && (
                <p className="rounded-2xl bg-paper px-4 py-6 text-center text-xs text-muted">
                  Aún no tienes conexiones.
                </p>
              )}
            </div>
          </Card>
        </div>
      </div>
    </div>
  )
}

function EmployerDashboard() {
  const gate = useGate(true)
  const me = useQuery({
    queryKey: ['employer-me'],
    queryFn: async () => (await api.get<EmployerMe>('/employers/me')).data,
  })
  const offers = useQuery({
    queryKey: ['my-offers', 1],
    queryFn: async () =>
      (await api.get<PagedResult<OfferListItem>>('/employers/me/offers', { params: { page: 1, pageSize: 5 } }))
        .data,
  })
  const proposals = useQuery({
    queryKey: ['proposals'],
    queryFn: async () => (await api.get<Proposal[]>('/proposals')).data,
  })
  const connections = useQuery({
    queryKey: ['connections', 1],
    queryFn: async () =>
      (await api.get<PagedResult<ConnectionListItem>>('/connections', { params: { page: 1, pageSize: 4 } }))
        .data,
  })
  const students = useQuery({
    queryKey: ['dashboard-students'],
    queryFn: async () =>
      (
        await api.get<PagedResult<import('@/lib/types').StudentPublic>>('/students', {
          params: { pageSize: 3, sort: 'reputation' },
        })
      ).data,
  })

  if (me.isLoading) return <PageLoader />

  const pendingProposals = proposals.data?.filter((item) => item.status === 'Pendiente') ?? []
  const activeConnections = connections.data?.items.filter((item) => item.status === 'EnCurso') ?? []

  return (
    <div className="space-y-7">
      <div className="flex flex-col gap-5 rounded-[2rem] bg-ink p-6 text-white sm:flex-row sm:items-center sm:justify-between sm:p-8">
        <div>
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent">
            {me.data?.type === 'Empresa' ? me.data.businessName ?? 'Tu empresa' : 'Empleador independiente'}
          </p>
          <h1 className="mt-2 font-display text-3xl font-semibold tracking-tight sm:text-4xl">
            Encuentra el talento que necesitas.
          </h1>
          <div className="mt-5 flex flex-wrap gap-2">
            <Link
              to="/ofertas/nueva"
              className="inline-flex items-center gap-2 rounded-full bg-accent px-5 py-2.5 text-sm font-semibold text-ink transition hover:bg-[#e8a933]"
            >
              <Plus className="h-4 w-4" /> Publicar oferta
            </Link>
            <Link
              to="/estudiantes"
              className="inline-flex items-center gap-2 rounded-full border border-white/25 px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-white/10"
            >
              <GraduationCap className="h-4 w-4" /> Buscar estudiantes
            </Link>
          </div>
        </div>
        <div className="rounded-2xl bg-white/5 p-4">
          <p className="text-xs font-semibold uppercase tracking-wide text-white/50">Tu reputación</p>
          <div className="mt-2 flex items-center gap-3">
            <span className="font-display text-4xl font-bold">
              {me.data?.reputation.average?.toFixed(1) ?? '—'}
            </span>
            <div>
              <RatingStars value={me.data?.reputation.average ?? null} className="text-white" />
              <p className="mt-1 text-xs text-white/60">{me.data?.reputation.count ?? 0} evaluaciones</p>
            </div>
          </div>
        </div>
      </div>

      <GateBanner gate={gate.data} />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          icon={<BriefcaseBusiness className="h-5 w-5" />}
          label="Ofertas publicadas"
          value={offers.data?.totalItems ?? 0}
          to="/mis-ofertas"
          tone="primary"
        />
        <StatCard
          icon={<Handshake className="h-5 w-5" />}
          label="Propuestas pendientes"
          value={pendingProposals.length}
          to="/conexiones?tab=Pendiente"
          tone="accent"
        />
        <StatCard
          icon={<CalendarClock className="h-5 w-5" />}
          label="Conexiones activas"
          value={activeConnections.length}
          to="/conexiones"
          tone="info"
        />
        <StatCard
          icon={<UsersRound className="h-5 w-5" />}
          label="Estudiantes disponibles"
          value={students.data?.totalItems ?? 0}
          to="/estudiantes"
          tone="success"
        />
      </div>

      <div className="grid gap-6 xl:grid-cols-[1.25fr_0.75fr]">
        <div className="space-y-6">
          <Card className="p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Tus ofertas recientes</h2>
              <Link to="/mis-ofertas" className="text-xs font-semibold text-primary hover:underline">
                Administrar
              </Link>
            </div>
            <div className="mt-4 space-y-3">
              {offers.isLoading && <Skeleton className="h-16" />}
              {offers.data?.items.map((offer) => (
                <Card
                  key={offer.id}
                  to={`/ofertas/${offer.id}`}
                  linkLabel={`Ver oferta ${offer.title}`}
                  className="flex flex-wrap items-center justify-between gap-3 rounded-2xl p-3.5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-ink">{offer.title}</p>
                    <p className="mt-0.5 text-xs text-muted">
                      {offer.applicationCount} postulantes · {dateShort(offer.createdAt)}
                    </p>
                  </div>
                  <div className="relative z-10 flex items-center gap-2">
                    <Badge tone={offer.status === 'Abierta' ? 'success' : 'neutral'}>
                      {offer.status}
                    </Badge>
                    <Link
                      to={`/mis-ofertas/${offer.id}/postulaciones`}
                      className="rounded-full bg-ink px-3 py-1.5 text-xs font-semibold text-white hover:bg-ink-soft"
                    >
                      Ver postulaciones
                    </Link>
                  </div>
                </Card>
              ))}
              {!offers.isLoading && !offers.data?.items.length && (
                <div className="rounded-2xl bg-paper px-4 py-8 text-center">
                  <p className="text-sm text-muted">Aún no has publicado ofertas.</p>
                  <Link
                    to="/ofertas/nueva"
                    className="mt-3 inline-flex items-center gap-2 text-sm font-semibold text-primary hover:underline"
                  >
                    <Plus className="h-4 w-4" /> Crear mi primera oferta
                  </Link>
                </div>
              )}
            </div>
          </Card>

          <div>
            <div className="mb-3 flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Estudiantes destacados</h2>
              <Link to="/estudiantes" className="text-xs font-semibold text-primary hover:underline">
                Ver todos
              </Link>
            </div>
            <div className="grid gap-4 md:grid-cols-2">
              {students.isLoading && <Skeleton className="h-48" />}
              {students.data?.items.slice(0, 2).map((student) => (
                <StudentCard key={student.id} student={student} />
              ))}
            </div>
          </div>
        </div>

        <div className="space-y-6">
          <Card className="p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Propuestas pendientes</h2>
              <Link to="/conexiones?tab=Pendiente" className="text-xs font-semibold text-primary hover:underline">
                Ver todas
              </Link>
            </div>
            <div className="mt-4 space-y-3">
              {pendingProposals.slice(0, 4).map((proposal) => (
                <div key={proposal.id} className="rounded-2xl border border-line p-3">
                  <p className="text-sm font-semibold text-ink">{proposal.student.firstName} {proposal.student.lastNameInitial}</p>
                  <p className="mt-0.5 text-[11px] text-muted">
                    {proposal.offerTitle ?? 'Invitación directa'} · {relative(proposal.createdAt)}
                  </p>
                  <div className="mt-2 flex items-center justify-between">
                    <ProposalStatusBadge status={proposal.status} />
                    <RatingStars value={proposal.student.reputation.average} />
                  </div>
                </div>
              ))}
              {!pendingProposals.length && (
                <p className="rounded-2xl bg-paper px-4 py-8 text-center text-xs text-muted">
                  Sin propuestas pendientes.
                </p>
              )}
            </div>
          </Card>

          <Card className="p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-display text-lg font-semibold text-ink">Conexiones recientes</h2>
              <Link to="/conexiones" className="text-xs font-semibold text-primary hover:underline">
                Ver todas
              </Link>
            </div>
            <div className="mt-4 space-y-3">
              {connections.data?.items.map((connection) => (
                <Link
                  key={connection.id}
                  to={`/conexiones/${connection.id}`}
                  className="flex items-center gap-3 rounded-2xl border border-line p-3 transition hover:border-primary/30"
                >
                  <ProfilePhoto
                    fileId={connection.student.photoFileId}
                    name={connection.counterpartDisplayName}
                    size="lg"
                  />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-semibold text-ink">
                      {connection.counterpartDisplayName}
                    </p>
                    <p className="truncate text-[11px] text-muted">
                      {connection.status === 'EnCurso' && connection.deadlineAt
                        ? `Responde antes del ${dateShort(connection.deadlineAt)}`
                        : connection.offerTitle ?? 'Selección directa'}
                    </p>
                  </div>
                  <ConnectionStatusBadge status={connection.status} />
                </Link>
              ))}
              {!connections.data?.items.length && (
                <p className="rounded-2xl bg-paper px-4 py-6 text-center text-xs text-muted">
                  Aún no tienes conexiones.
                </p>
              )}
            </div>
          </Card>
        </div>
      </div>
    </div>
  )
}

function AdminDashboard() {
  const stats = useQuery({
    queryKey: ['admin-stats'],
    queryFn: async () => (await api.get<AdminStats>('/admin/stats')).data,
  })
  const flagged = useQuery({
    queryKey: ['admin-flagged'],
    queryFn: async () => (await api.get<FlaggedAccount[]>('/admin/flagged-accounts')).data,
  })

  return (
    <div className="space-y-7">
      <div className="flex flex-col gap-4 rounded-[2rem] bg-ink p-6 text-white sm:flex-row sm:items-center sm:justify-between sm:p-8">
        <div>
          <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent">Administración</p>
          <h1 className="mt-2 font-display text-3xl font-semibold tracking-tight sm:text-4xl">
            Salud general de Puente
          </h1>
          <p className="mt-2 text-sm text-white/65">
            Revisa catálogos, configura plazos y resuelve cuentas marcadas.
          </p>
        </div>
        <div className="flex gap-2">
          <Link
            to="/admin/revision"
            className="inline-flex items-center gap-2 rounded-full bg-accent px-4 py-2.5 text-sm font-semibold text-ink hover:bg-[#e8a933]"
          >
            <Flag className="h-4 w-4" /> Revisión
          </Link>
          <Link
            to="/admin/umbrales"
            className="inline-flex items-center gap-2 rounded-full border border-white/25 px-4 py-2.5 text-sm font-semibold text-white hover:bg-white/10"
          >
            Configuración
          </Link>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <AdminStat icon={<UsersRound className="h-5 w-5" />} label="Usuarios totales" value={stats.data?.totalUsers} />
        <AdminStat icon={<GraduationCap className="h-5 w-5" />} label="Estudiantes" value={stats.data?.students} />
        <AdminStat icon={<BriefcaseBusiness className="h-5 w-5" />} label="Empleadores" value={stats.data?.employers} />
        <AdminStat icon={<CalendarClock className="h-5 w-5" />} label="Conexiones activas" value={stats.data?.activeConnections} />
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card className="p-5">
          <h2 className="font-display text-lg font-semibold text-ink">Actividad de la plataforma</h2>
          <div className="mt-5 space-y-4">
            {[
              ['Ofertas abiertas', stats.data?.openOffers ?? 0, <BriefcaseBusiness key="o" className="h-5 w-5" />],
              ['Conexiones activas', stats.data?.activeConnections ?? 0, <Handshake key="c" className="h-5 w-5" />],
              ['Revisiones pendientes', stats.data?.pendingReviews ?? 0, <Flag key="f" className="h-5 w-5" />],
            ].map(([label, value, icon]) => (
              <div key={String(label)} className="flex items-center gap-4 rounded-2xl bg-paper p-4">
                <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-surface text-primary shadow-sm">
                  {icon as React.ReactNode}
                </span>
                <div className="flex-1">
                  <p className="text-sm font-semibold text-ink">{label as string}</p>
                </div>
                <span className="font-display text-2xl font-bold text-ink">{value as number}</span>
              </div>
            ))}
          </div>
        </Card>

        <Card className="p-5">
          <div className="flex items-center justify-between">
            <h2 className="font-display text-lg font-semibold text-ink">Cuentas marcadas</h2>
            <Link to="/admin/revision" className="text-xs font-semibold text-primary hover:underline">
              Ver revisión
            </Link>
          </div>
          <div className="mt-4 space-y-3">
            {flagged.data?.slice(0, 4).map((item) => (
              <div key={item.reviewId} className="flex items-center gap-3 rounded-2xl border border-line p-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-danger-soft text-danger">
                  <Flag className="h-4 w-4" />
                </span>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-semibold text-ink">{item.fullName}</p>
                  <p className="truncate text-[11px] text-muted">{item.reason}</p>
                </div>
                <Badge tone={item.status === 'Pendiente' ? 'warn' : 'neutral'}>{item.status}</Badge>
              </div>
            ))}
            {!flagged.data?.length && (
              <p className="rounded-2xl bg-paper px-4 py-8 text-center text-sm text-muted">
                No hay cuentas marcadas. Todo en orden.
              </p>
            )}
          </div>
        </Card>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <AdminLink
          to="/admin/catalogos"
          icon={<ShieldCheck className="h-5 w-5" />}
          title="Catálogos"
          text="Instituciones, carreras, comunas, categorías e idiomas."
        />
        <AdminLink
          to="/admin/umbrales"
          icon={<Clock3 className="h-5 w-5" />}
          title="Umbrales y plazos"
          text="Penalizaciones, ventanas de calificación y paginación."
        />
        <AdminLink
          to="/admin/revision"
          icon={<Flag className="h-5 w-5" />}
          title="Revisión manual"
          text="Aprueba o rechaza cuentas marcadas automáticamente."
        />
      </div>
    </div>
  )
}

function StatCard({
  icon,
  label,
  value,
  hint,
  to,
  tone,
}: {
  icon: React.ReactNode
  label: string
  value: string | number
  hint?: string
  to: string
  tone: 'primary' | 'accent' | 'info' | 'success'
}) {
  const tones = {
    primary: 'bg-primary-soft text-primary-dark',
    accent: 'bg-accent-soft text-[#8a5c07]',
    info: 'bg-info-soft text-info',
    success: 'bg-success-soft text-success',
  }
  return (
    <Link to={to}>
      <Card className="h-full p-5 transition hover:-translate-y-0.5 hover:border-primary/30">
        <div className="flex items-start justify-between">
          <span className={cn('flex h-11 w-11 items-center justify-center rounded-2xl', tones[tone])}>
            {icon}
          </span>
          <ArrowRight className="h-4 w-4 text-muted" />
        </div>
        <p className="mt-4 font-display text-3xl font-bold text-ink">{value}</p>
        <p className="mt-1 text-sm font-medium text-ink-soft">{label}</p>
        {hint && <p className="mt-0.5 text-xs text-muted">{hint}</p>}
      </Card>
    </Link>
  )
}

function AdminStat({
  icon,
  label,
  value,
}: {
  icon: React.ReactNode
  label: string
  value?: number
}) {
  return (
    <Card className="p-5">
      <span className="flex h-11 w-11 items-center justify-center rounded-2xl bg-paper-2 text-ink-soft">
        {icon}
      </span>
      <p className="mt-4 font-display text-3xl font-bold text-ink">{value ?? '—'}</p>
      <p className="mt-1 text-sm text-muted">{label}</p>
    </Card>
  )
}

function AdminLink({
  to,
  icon,
  title,
  text,
}: {
  to: string
  icon: React.ReactNode
  title: string
  text: string
}) {
  return (
    <Link to={to}>
      <Card className="h-full p-5 transition hover:-translate-y-0.5 hover:border-primary/30">
        <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary-soft text-primary">
          {icon}
        </span>
        <p className="mt-3 font-display text-base font-semibold text-ink">{title}</p>
        <p className="mt-1 text-xs leading-relaxed text-muted">{text}</p>
      </Card>
    </Link>
  )
}


