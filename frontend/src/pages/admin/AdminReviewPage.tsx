import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { CheckCircle2, Flag, Mail, ShieldAlert, UserRound, XCircle } from 'lucide-react'
import { useMemo, useState } from 'react'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { dateTime, relative } from '@/lib/format'
import type { FlaggedAccount, ReviewStatus } from '@/lib/types'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyState,
  Field,
  Modal,
  PageLoader,
  SectionHeader,
  Select,
  Tabs,
  Textarea,
} from '@/components/ui'

type TabValue = 'Pendiente' | 'Todas'

export function AdminReviewPage() {
  const queryClient = useQueryClient()
  const [tab, setTab] = useState<TabValue>('Pendiente')
  const [selected, setSelected] = useState<FlaggedAccount | null>(null)
  const [status, setStatus] = useState<ReviewStatus>('Aprobada')
  const [notes, setNotes] = useState('')

  const flagged = useQuery({
    queryKey: ['admin-flagged'],
    queryFn: async () => (await api.get<FlaggedAccount[]>('/admin/flagged-accounts')).data,
  })

  const review = useMutation({
    mutationFn: async () => {
      if (!selected) return
      if (status === 'Rechazada' && !notes.trim()) {
        throw new Error('Agrega una nota explicando el bloqueo antes de rechazar la cuenta.')
      }
      await api.post(`/admin/flagged-accounts/${selected.reviewId}/review`, {
        status,
        notes: notes.trim() || null,
      })
    },
    onSuccess: () => {
      toast.success('Revisión registrada. La persona recibió una notificación.')
      setSelected(null)
      setNotes('')
      queryClient.invalidateQueries({ queryKey: ['admin-flagged'] })
      queryClient.invalidateQueries({ queryKey: ['admin-stats'] })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const all = flagged.data ?? []
  const pending = useMemo(() => all.filter((item) => item.status === 'Pendiente'), [all])
  const shown = tab === 'Pendiente' ? pending : all

  if (flagged.isLoading) return <PageLoader />

  const openReview = (item: FlaggedAccount) => {
    setSelected(item)
    setStatus('Aprobada')
    setNotes(item.notes ?? '')
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Administración"
        title="Revisión de cuentas"
        description="Cuentas marcadas automáticamente por datos sospechosos. Revisa el contexto y decide si aprobar o bloquear."
      />

      <div className="grid gap-4 sm:grid-cols-3">
        {[
          ['Pendientes', pending.length, 'warn'],
          ['Aprobadas', all.filter((item) => item.status === 'Aprobada').length, 'success'],
          ['Rechazadas', all.filter((item) => item.status === 'Rechazada').length, 'danger'],
        ].map(([label, value, tone]) => (
          <Card key={String(label)} className="flex items-center gap-4 p-5">
            <span
              className={`flex h-11 w-11 items-center justify-center rounded-2xl ${
                tone === 'warn'
                  ? 'bg-accent-soft text-[#8a5c07]'
                  : tone === 'success'
                    ? 'bg-success-soft text-success'
                    : 'bg-danger-soft text-danger'
              }`}
            >
              <Flag className="h-5 w-5" />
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
          { value: 'Pendiente', label: 'Pendientes', count: pending.length },
          { value: 'Todas', label: 'Todas', count: all.length },
        ]}
      />

      {!shown.length && (
        <EmptyState
          icon={<Flag className="h-6 w-6" />}
          title={tab === 'Pendiente' ? 'No hay cuentas pendientes' : 'Aún no hay revisiones'}
          description="Las cuentas marcadas por la heurística local aparecerán aquí para revisión manual."
        />
      )}

      <div className="space-y-3">
        {shown.map((item) => (
          <Card key={item.reviewId} className="p-5">
            <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-paper-2 text-ink-soft">
                    <UserRound className="h-4 w-4" />
                  </span>
                  <p className="font-display text-base font-semibold text-ink">{item.fullName}</p>
                  <Badge tone={item.role === 'Estudiante' ? 'primary' : 'info'}>{item.role}</Badge>
                  <ReviewBadge status={item.status} />
                </div>
                <p className="mt-1.5 inline-flex items-center gap-1.5 text-xs text-muted">
                  <Mail className="h-3.5 w-3.5" /> {item.email}
                </p>
                <p className="mt-1 text-sm text-ink-soft">{item.reason}</p>
                <p className="mt-1 text-[11px] text-muted">
                  Marcada {relative(item.createdAt)} · {dateTime(item.createdAt)}
                  {item.reviewedAt ? ` · Revisada ${dateTime(item.reviewedAt)}` : ''}
                </p>
                {item.notes && (
                  <p className="mt-2 rounded-xl bg-paper px-3 py-2 text-xs text-ink-soft">
                    Nota: {item.notes}
                  </p>
                )}
              </div>
              <div className="flex shrink-0 gap-2">
                {item.status === 'Pendiente' || item.status === 'Revisada' ? (
                  <Button size="sm" onClick={() => openReview(item)}>
                    <ShieldAlert className="h-4 w-4" /> Revisar
                  </Button>
                ) : (
                  <span className="text-xs text-muted">Revisión cerrada</span>
                )}
              </div>
            </div>
          </Card>
        ))}
      </div>

      <Modal
        open={!!selected}
        onOpenChange={(value) => {
          if (!value) setSelected(null)
        }}
        title="Registrar revisión"
        description={selected ? `${selected.fullName} · ${selected.email}` : undefined}
        footer={
          <>
            <Button variant="outline" onClick={() => setSelected(null)}>
              Cancelar
            </Button>
            <Button
              variant={status === 'Rechazada' ? 'danger' : 'primary'}
              loading={review.isPending}
              onClick={() => review.mutate()}
            >
              {status === 'Rechazada' ? 'Bloquear cuenta' : 'Guardar revisión'}
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          <Alert tone="info" title="Motivo de la marca">
            {selected?.reason}
          </Alert>

          <Field label="Resultado" hint="Aprueba para quitar la marca, o rechaza para bloquear la cuenta.">
            <Select value={status} onChange={(event) => setStatus(event.target.value as ReviewStatus)}>
              <option value="Aprobada">Aprobar cuenta</option>
              <option value="Rechazada">Rechazar y bloquear</option>
              <option value="Revisada">Solo registrar revisión</option>
            </Select>
          </Field>

          <Field
            label="Notas internas"
            hint="Se incluyen en la notificación enviada a la persona revisada."
          >
            <Textarea
              maxLength={800}
              className="min-h-24"
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
              placeholder="Contexto de la decisión…"
            />
          </Field>

          {status === 'Rechazada' && (
            <Alert tone="danger" title="Esta acción bloquea la cuenta">
              La persona no podrá iniciar sesión ni operar hasta que se revierta manualmente. Las
              notas son obligatorias.
            </Alert>
          )}
        </div>
      </Modal>
    </div>
  )
}

function ReviewBadge({ status }: { status: ReviewStatus }) {
  if (status === 'Pendiente') return <Badge tone="warn">Pendiente</Badge>
  if (status === 'Aprobada')
    return (
      <Badge tone="success">
        <CheckCircle2 className="h-3.5 w-3.5" /> Aprobada
      </Badge>
    )
  if (status === 'Rechazada')
    return (
      <Badge tone="danger">
        <XCircle className="h-3.5 w-3.5" /> Rechazada
      </Badge>
    )
  return <Badge tone="neutral">Revisada</Badge>
}
