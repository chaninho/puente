import * as DropdownMenu from '@radix-ui/react-dropdown-menu'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Bell, CheckCheck, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { cn } from '@/lib/cn'
import { relative } from '@/lib/format'
import type { NotificationsResponse } from '@/lib/types'
import { useConfirmDialog } from '@/components/ConfirmDialog'

export function NotificationBell() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const { confirm, dialog } = useConfirmDialog()

  const { data } = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => (await api.get<NotificationsResponse>('/notifications?take=12')).data,
    refetchInterval: 60_000,
  })

  const markAll = useMutation({
    mutationFn: async () => api.post('/notifications/read-all'),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  })

  const markRead = useMutation({
    mutationFn: async (id: string) => api.post(`/notifications/${id}/read`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  })

  const clear = useMutation({
    mutationFn: async () => api.delete('/notifications'),
    onSuccess: () => {
      toast.success('Notificaciones limpiadas.')
      queryClient.invalidateQueries({ queryKey: ['notifications'] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  const unread = data?.unreadCount ?? 0

  return (
    <>
      <DropdownMenu.Root open={open} onOpenChange={setOpen}>
        <DropdownMenu.Trigger asChild>
          <button
            type="button"
            className="relative flex h-10 w-10 items-center justify-center rounded-full border border-line bg-surface text-ink-soft transition hover:border-primary/40 hover:text-primary"
            aria-label="Notificaciones"
          >
            <Bell className="h-[18px] w-[18px]" />
            {unread > 0 && (
              <span className="absolute -right-0.5 -top-0.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-danger px-1 text-[10px] font-bold text-white">
                {unread > 9 ? '9+' : unread}
              </span>
            )}
          </button>
        </DropdownMenu.Trigger>
        <DropdownMenu.Portal>
          <DropdownMenu.Content
            align="end"
            sideOffset={10}
            className="z-50 w-[min(92vw,380px)] overflow-hidden rounded-3xl border border-line bg-surface shadow-float"
          >
            <div className="flex items-center justify-between gap-3 border-b border-line px-4 py-3">
              <p className="font-display text-sm font-semibold text-ink">Notificaciones</p>
              <div className="flex items-center gap-3">
                {unread > 0 && (
                  <button
                    type="button"
                    onClick={() => markAll.mutate()}
                    className="inline-flex items-center gap-1 text-xs font-semibold text-primary hover:underline"
                  >
                    <CheckCheck className="h-3.5 w-3.5" /> Marcar leídas
                  </button>
                )}
                {!!data?.items.length && (
                  <button
                    type="button"
                    onClick={() => {
                      setOpen(false)
                      confirm({
                        title: 'Limpiar notificaciones',
                        description:
                          'Se eliminarán todas tus notificaciones. Esta acción no se puede deshacer.',
                        confirmLabel: 'Limpiar',
                        tone: 'danger',
                        onConfirm: () => clear.mutate(),
                      })
                    }}
                    className="inline-flex items-center gap-1 text-xs font-semibold text-danger hover:underline"
                  >
                    <Trash2 className="h-3.5 w-3.5" /> Limpiar
                  </button>
                )}
              </div>
            </div>
            <div className="max-h-[min(60vh,420px)] overflow-y-auto">
              {!data?.items.length && (
                <p className="px-4 py-8 text-center text-sm text-muted">No tienes notificaciones.</p>
              )}
              {data?.items.map((item) => (
                <DropdownMenu.Item
                  key={item.id}
                  onSelect={() => {
                    if (!item.isRead) markRead.mutate(item.id)
                    if (item.link) navigate(item.link)
                  }}
                  className={cn(
                    'cursor-pointer border-b border-line/60 px-4 py-3 text-left outline-none transition last:border-0 focus:bg-paper',
                    !item.isRead && 'bg-primary-soft/30',
                  )}
                >
                  <div className="flex items-start gap-2">
                    {!item.isRead && (
                      <span className="mt-1.5 h-2 w-2 shrink-0 rounded-full bg-primary" />
                    )}
                    <div className={cn(!item.isRead ? 'text-ink' : 'text-ink-soft')}>
                      <p className="text-sm font-semibold">{item.title}</p>
                      <p className="mt-0.5 line-clamp-2 text-xs text-muted">{item.body}</p>
                      <p className="mt-1 text-[11px] text-muted/80">{relative(item.createdAt)}</p>
                    </div>
                  </div>
                </DropdownMenu.Item>
              ))}
            </div>
          </DropdownMenu.Content>
        </DropdownMenu.Portal>
      </DropdownMenu.Root>

      {dialog}
    </>
  )
}
