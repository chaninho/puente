import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { BriefcaseBusiness, Pencil, Plus, UsersRound } from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { dateShort, money, offerTypeLabel } from '@/lib/format'
import type { OfferListItem, PagedResult } from '@/lib/types'
import {
  Badge,
  Button,
  Card,
  EmptyState,
  Pagination,
  SectionHeader,
  Skeleton,
} from '@/components/ui'
import { useConfirmDialog } from '@/components/ConfirmDialog'

export function MyOffersPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [page, setPage] = useState(1)
  const { confirm, dialog } = useConfirmDialog()

  const offers = useQuery({
    queryKey: ['my-offers', page],
    queryFn: async () =>
      (await api.get<PagedResult<OfferListItem>>('/employers/me/offers', { params: { page, pageSize: 10 } }))
        .data,
  })

  const close = useMutation({
    mutationFn: async (id: string) => api.post(`/offers/${id}/close`),
    onSuccess: () => {
      toast.success('Oferta cerrada.')
      queryClient.invalidateQueries({ queryKey: ['my-offers'] })
    },
    onError: (error) => toast.error(getApiError(error).message),
  })

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Gestión"
        title="Mis ofertas"
        description="Publica, edita y revisa las postulaciones de cada oportunidad."
        action={
          <Button onClick={() => navigate('/ofertas/nueva')}>
            <Plus className="h-4 w-4" /> Nueva oferta
          </Button>
        }
      />

      {offers.isLoading && (
        <div className="space-y-3">
          {Array.from({ length: 4 }).map((_, index) => (
            <Skeleton key={index} className="h-28 rounded-3xl" />
          ))}
        </div>
      )}

      {!offers.isLoading && !offers.data?.items.length && (
        <EmptyState
          icon={<BriefcaseBusiness className="h-6 w-6" />}
          title="Aún no tienes ofertas"
          description="Publica tu primera oportunidad y empieza a recibir postulaciones de estudiantes verificados."
          action={<Button onClick={() => navigate('/ofertas/nueva')}>Crear oferta</Button>}
        />
      )}

      <div className="space-y-3">
        {offers.data?.items.map((offer) => (
          <Card
            key={offer.id}
            to={`/ofertas/${offer.id}`}
            linkLabel={`Ver oferta ${offer.title}`}
            className="p-5 transition hover:-translate-y-0.5 hover:border-primary/30 hover:shadow-soft"
          >
            <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <Badge tone={offer.status === 'Abierta' ? 'success' : 'neutral'}>{offer.status}</Badge>
                  <Badge tone={offer.type === 'Puntual' ? 'info' : 'primary'}>
                    {offerTypeLabel[offer.type]}
                  </Badge>
                  <span className="text-xs text-muted">
                    {offer.categories[0]?.name ?? 'Sin habilidades'} · {offer.commune.name}
                  </span>
                </div>
                <p className="mt-2 block font-display text-lg font-semibold text-ink">{offer.title}</p>
                <div className="mt-1.5 flex flex-wrap items-center gap-x-4 gap-y-1 text-xs text-muted">
                  <span className="inline-flex items-center gap-1">
                    <UsersRound className="h-3.5 w-3.5" /> {offer.applicationCount} postulantes
                  </span>
                  <span>Publicada {dateShort(offer.createdAt)}</span>
                  <span className="font-semibold text-ink">{money(offer.amount, offer.paymentUnit)}</span>
                </div>
              </div>
              <div className="relative z-10 flex flex-wrap items-center gap-2">
                <Button variant="outline" size="sm" onClick={() => navigate(`/ofertas/${offer.id}/editar`)}>
                  <Pencil className="h-4 w-4" /> Editar
                </Button>
                {offer.status === 'Abierta' && (
                  <Button
                    variant="danger"
                    size="sm"
                    loading={close.isPending}
                    onClick={() =>
                      confirm({
                        title: 'Cerrar oferta',
                        description:
                          'La oferta dejará de recibir postulaciones y quedará marcada como cerrada.',
                        confirmLabel: 'Cerrar oferta',
                        tone: 'danger',
                        onConfirm: () => close.mutate(offer.id),
                      })
                    }
                  >
                    Cerrar
                  </Button>
                )}
              </div>
            </div>
          </Card>
        ))}
      </div>

      <Pagination page={offers.data?.page ?? 1} totalPages={offers.data?.totalPages ?? 1} onChange={setPage} />

      {dialog}
    </div>
  )
}
