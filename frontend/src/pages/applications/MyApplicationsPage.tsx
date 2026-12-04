import { useQuery } from '@tanstack/react-query'
import { ArrowRight, BadgeCheck, BriefcaseBusiness, Clock3 } from 'lucide-react'
import { Link } from 'react-router-dom'
import { api } from '@/lib/api'
import { dateShort, relative } from '@/lib/format'
import type { ApplicationSummary } from '@/lib/types'
import { Badge, Card, EmptyState, PageLoader, SectionHeader, Tabs } from '@/components/ui'
import { useState } from 'react'
import { ApplicationStatusBadge, OfferStatusBadge } from '@/components/domain'

export function MyApplicationsPage() {
  const [tab, setTab] = useState<'pendientes' | 'todas'>('pendientes')
  const applications = useQuery({
    queryKey: ['applications-me'],
    queryFn: async () => (await api.get<ApplicationSummary[]>('/applications/me')).data,
  })

  if (applications.isLoading) return <PageLoader />

  const all = applications.data ?? []
  const pending = all.filter((item) => item.status === 'Pendiente')
  const shown = tab === 'pendientes' ? pending : all

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Seguimiento"
        title="Mis postulaciones"
        description="Revisa el estado de las ofertas a las que postulaste. Si el empleador te selecciona, recibirás una propuesta."
      />

      <div className="grid gap-4 sm:grid-cols-3">
        {[
          ['Postulaciones enviadas', all.length, <BriefcaseBusiness key="b" className="h-5 w-5" />],
          [
            'Pendientes',
            pending.length,
            <Clock3 key="c" className="h-5 w-5" />,
          ],
          [
            'Aceptadas',
            all.filter((item) => item.status === 'Aceptada').length,
            <BadgeCheck key="a" className="h-5 w-5" />,
          ],
        ].map(([label, value, icon]) => (
          <Card key={String(label)} className="flex items-center gap-4 p-5">
            <span className="flex h-11 w-11 items-center justify-center rounded-2xl bg-primary-soft text-primary">
              {icon as React.ReactNode}
            </span>
            <div>
              <p className="font-display text-2xl font-bold text-ink">{value as number}</p>
              <p className="text-xs text-muted">{label as string}</p>
            </div>
          </Card>
        ))}
      </div>

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { value: 'pendientes', label: 'Pendientes', count: pending.length },
          { value: 'todas', label: 'Todas', count: all.length },
        ]}
      />

      {!shown.length && (
        <EmptyState
          icon={<BriefcaseBusiness className="h-6 w-6" />}
          title={tab === 'pendientes' ? 'No tienes postulaciones pendientes' : 'Aún no postulas a ninguna oferta'}
          description="Explora las ofertas abiertas y envía tu perfil. Los empleadores también pueden invitarte directamente."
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
        {shown.map((application) => (
          <Card
            key={application.id}
            to={`/ofertas/${application.offerId}`}
            linkLabel={`Ver oferta ${application.offerTitle}`}
            className="p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
          >
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <ApplicationStatusBadge status={application.status} />
                  <OfferStatusBadge status={application.offerStatus} />
                  {application.proposalId && <Badge tone="primary">Propuesta recibida</Badge>}
                </div>
                <p className="mt-2 block font-display text-lg font-semibold text-ink">
                  {application.offerTitle}
                </p>
                <p className="mt-1 text-xs text-muted">
                  Postulaste {relative(application.createdAt)} · {dateShort(application.createdAt)}
                </p>
              </div>
              <Link
                to={application.proposalId ? '/conexiones' : `/ofertas/${application.offerId}`}
                className="relative z-10 inline-flex h-9 shrink-0 items-center justify-center gap-1 rounded-full border border-line px-4 text-xs font-semibold text-ink-soft transition hover:border-primary/40 hover:text-primary"
              >
                {application.proposalId ? 'Ver propuesta' : 'Ver oferta'}
                <ArrowRight className="h-3.5 w-3.5" />
              </Link>
            </div>
          </Card>
        ))}
      </div>
    </div>
  )
}
