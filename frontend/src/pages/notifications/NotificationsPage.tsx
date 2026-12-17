import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Bell,
  BellRing,
  CalendarClock,
  CheckCheck,
  Handshake,
  MessageSquare,
  Star,
  UserCheck,
  XCircle,
} from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { api } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dateTime, relative } from '@/lib/format'
import type { Notification, NotificationType, NotificationsResponse } from '@/lib/types'
import { Button, Card, EmptyState, PageLoader, SectionHeader, Tabs } from '@/components/ui'
import { useState } from 'react'

const icons: Record<NotificationType, React.ReactNode> = {
  PropuestaRecibida: <MessageSquare className="h-4 w-4" />,
  PropuestaAceptada: <UserCheck className="h-4 w-4" />,
  PropuestaRechazada: <XCircle className="h-4 w-4" />,
  ConexionCreada: <Handshake className="h-4 w-4" />,
  ContactoPendiente: <CalendarClock className="h-4 w-4" />,
  AcuerdoPendiente: <CalendarClock className="h-4 w-4" />,
  CalificacionDisponible: <Star className="h-4 w-4" />,
  Penalizacion: <BellRing className="h-4 w-4" />,
  CuentaRevisada: <UserCheck className="h-4 w-4" />,
  PostulacionRecibida: <MessageSquare className="h-4 w-4" />,
}

export function NotificationsPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<'todas' | 'noleidas'>('todas')

  const notifications = useQuery({
    queryKey: ['notifications', 'page'],
    queryFn: async () => (await api.get<NotificationsResponse>('/notifications?take=100')).data,
    refetchInterval: 30_000,
  })

  const markRead = useMutation({
    mutationFn: async (id: string) => api.post(`/notifications/${id}/read`),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
      queryClient.invalidateQueries({ queryKey: ['notifications', 'page'] })
    },
  })

  const markAll = useMutation({
    mutationFn: async () => api.post('/notifications/read-all'),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
      queryClient.invalidateQueries({ queryKey: ['notifications', 'page'] })
    },
  })

  if (notifications.isLoading) return <PageLoader />

  const all = notifications.data?.items ?? []
  const unread = all.filter((item) => !item.isRead)
  const shown = tab === 'todas' ? all : unread

  const open = (item: Notification) => {
    if (!item.isRead) markRead.mutate(item.id)
    if (item.link) navigate(item.link)
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Actividad"
        title="Notificaciones"
        description="Propuestas, plazos y evaluaciones. Mantente al día para no perder oportunidades."
        action={
          unread.length > 0 ? (
            <Button variant="outline" loading={markAll.isPending} onClick={() => markAll.mutate()}>
              <CheckCheck className="h-4 w-4" /> Marcar todas como leídas
            </Button>
          ) : undefined
        }
      />

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { value: 'todas', label: 'Todas', count: all.length },
          { value: 'noleidas', label: 'No leídas', count: unread.length },
        ]}
      />

      {!shown.length && (
        <EmptyState
          icon={<Bell className="h-6 w-6" />}
          title={tab === 'noleidas' ? 'No tienes notificaciones sin leer' : 'Aún no tienes notificaciones'}
          description="Cuando recibas propuestas, cambios de estado o evaluaciones, aparecerán aquí."
        />
      )}

      <div className="space-y-2.5">
        {shown.map((item) => (
          <button
            key={item.id}
            type="button"
            onClick={() => open(item)}
            className={cn(
              'flex w-full items-start gap-4 rounded-3xl border p-4 text-left transition hover:border-primary/40',
              item.isRead ? 'border-line bg-surface' : 'border-primary/25 bg-primary-soft/30',
            )}
          >
            <span
              className={cn(
                'flex h-10 w-10 shrink-0 items-center justify-center rounded-2xl',
                item.isRead ? 'bg-paper-2 text-muted' : 'bg-primary text-white',
              )}
            >
              {icons[item.type] ?? <Bell className="h-4 w-4" />}
            </span>
            <div className="min-w-0 flex-1">
              <div className="flex flex-wrap items-center gap-2">
                <p className="text-sm font-semibold text-ink">{item.title}</p>
                {!item.isRead && <span className="h-2 w-2 rounded-full bg-primary" />}
              </div>
              <p className="mt-1 text-sm text-muted">{item.body}</p>
              <p className="mt-1.5 text-[11px] text-muted/80">
                {relative(item.createdAt)} · {dateTime(item.createdAt)}
              </p>
            </div>
            {item.link && <span className="text-xs font-semibold text-primary">Ver →</span>}
          </button>
        ))}
      </div>

      {shown.length > 0 && (
        <Card className="bg-paper p-4 text-center text-xs text-muted">
          Se muestran hasta 100 notificaciones. Las más antiguas se archivan automáticamente.
        </Card>
      )}
    </div>
  )
}
