import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Building2, Pencil, Plus, Trash2 } from 'lucide-react'
import { useMemo, useState } from 'react'
import { toast } from 'sonner'
import { api, getApiError } from '@/lib/api'
import { institutionTypeLabel, tagTypeLabel } from '@/lib/format'
import type { InstitutionType, TagTargetRole, TagType } from '@/lib/types'
import {
  Badge,
  Button,
  Card,
  EmptyState,
  Field,
  Input,
  Modal,
  PageLoader,
  SectionHeader,
  Select,
  Tabs,
} from '@/components/ui'
import { useConfirmDialog } from '@/components/ConfirmDialog'

type CatalogKey = 'categorias' | 'carreras' | 'comunas' | 'idiomas' | 'instituciones' | 'etiquetas'

interface CatalogItem {
  id: string
  name?: string
  text?: string
  region?: string
  type?: InstitutionType | TagType
  domains?: string[]
  targetRole?: TagTargetRole
}

const catalogs: { key: CatalogKey; label: string; description: string }[] = [
  { key: 'categorias', label: 'Categorías', description: 'Habilidades y áreas de trabajo.' },
  { key: 'carreras', label: 'Carreras', description: 'Carreras disponibles para estudiantes.' },
  { key: 'comunas', label: 'Comunas', description: 'Ubicaciones agrupadas por región.' },
  { key: 'idiomas', label: 'Idiomas', description: 'Idiomas declarables en el perfil.' },
  { key: 'instituciones', label: 'Instituciones', description: 'Casas de estudio y sus dominios.' },
  { key: 'etiquetas', label: 'Etiquetas', description: 'Etiquetas de evaluación por rol.' },
]

const emptyForm = {
  name: '',
  region: '',
  institutionType: 'Universidad' as InstitutionType,
  domains: '',
  targetRole: 'Estudiante' as TagTargetRole,
  tagType: 'Positiva' as TagType,
}

export function AdminCatalogsPage() {
  const queryClient = useQueryClient()
  const [selected, setSelected] = useState<CatalogKey>('categorias')
  const [open, setOpen] = useState(false)
  const [editing, setEditing] = useState<CatalogItem | null>(null)
  const [form, setForm] = useState(emptyForm)
  const { confirm, dialog } = useConfirmDialog()

  const list = useQuery({
    queryKey: ['admin-catalog', selected],
    queryFn: async () => (await api.get<CatalogItem[]>(`/admin/catalogs/${selected}`)).data,
  })

  const regions = useQuery({
    queryKey: ['catalogs', 'regiones'],
    queryFn: async () => (await api.get<string[]>('/catalogs/regiones')).data,
    enabled: selected === 'comunas',
  })

  const meta = useMemo(() => catalogs.find((item) => item.key === selected)!, [selected])

  const communeGroups = useMemo(() => {
    if (selected !== 'comunas') return []
    const items = list.data ?? []
    return (regions.data ?? [])
      .map((region) => ({ region, items: items.filter((item) => item.region === region) }))
      .filter((group) => group.items.length > 0)
  }, [selected, list.data, regions.data])

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ['admin-catalog', selected] })
    void queryClient.invalidateQueries({ queryKey: ['catalogs'] })
  }

  const save = useMutation({
    mutationFn: async () => {
      if (!form.name.trim()) throw new Error('El nombre es obligatorio.')
      if (selected === 'comunas' && !form.region.trim())
        throw new Error('Selecciona una región.')
      if (selected === 'instituciones' && !form.domains.trim())
        throw new Error('Agrega al menos un dominio institucional.')

      const payload = {
        name: form.name.trim(),
        region: selected === 'comunas' ? form.region.trim() : null,
        institutionType: selected === 'instituciones' ? form.institutionType : null,
        domains:
          selected === 'instituciones'
            ? form.domains
                .split(/[,\s]+/)
                .map((domain) => domain.trim().toLowerCase())
                .filter(Boolean)
            : null,
        targetRole: selected === 'etiquetas' ? form.targetRole : null,
        tagType: selected === 'etiquetas' ? form.tagType : null,
      }

      if (editing) await api.put(`/admin/catalogs/${selected}/${editing.id}`, payload)
      else await api.post(`/admin/catalogs/${selected}`, payload)
    },
    onSuccess: () => {
      toast.success(editing ? 'Registro actualizado.' : 'Registro creado.')
      setOpen(false)
      setEditing(null)
      invalidate()
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const remove = useMutation({
    mutationFn: async (id: string) => api.delete(`/admin/catalogs/${selected}/${id}`),
    onSuccess: () => {
      toast.success('Registro desactivado.')
      invalidate()
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const startCreate = () => {
    setEditing(null)
    setForm({ ...emptyForm, name: '', region: '', domains: '' })
    setOpen(true)
  }

  const startEdit = (item: CatalogItem) => {
    setEditing(item)
    setForm({
      name: item.name ?? item.text ?? '',
      region: item.region ?? '',
      institutionType:
        selected === 'instituciones' ? ((item.type as InstitutionType) ?? 'Universidad') : 'Universidad',
      domains: item.domains?.join(', ') ?? '',
      targetRole: (item.targetRole as TagTargetRole) ?? 'Estudiante',
      tagType:
        selected === 'etiquetas' ? ((item.type as TagType) ?? 'Positiva') : 'Positiva',
    })
    setOpen(true)
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Administración"
        title="Catálogos"
        description="Gestiona las opciones que usan estudiantes y empleadores. Los registros eliminados se desactivan para no romper datos históricos."
        action={
          <Button onClick={startCreate}>
            <Plus className="h-4 w-4" /> Añadir
          </Button>
        }
      />

      <Tabs
        value={selected}
        onChange={(value) => setSelected(value)}
        items={catalogs.map((item) => ({ value: item.key, label: item.label }))}
      />

      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="font-display text-lg font-semibold text-ink">{meta.label}</h2>
          <p className="text-sm text-muted">{meta.description}</p>
        </div>
        <Badge tone="neutral">{list.data?.length ?? 0} registros</Badge>
      </div>

      {list.isLoading && <PageLoader />}

      {!list.isLoading && !list.data?.length && (
        <EmptyState
          icon={<Building2 className="h-6 w-6" />}
          title="No hay registros"
          description="Crea el primer registro de este catálogo."
          action={<Button onClick={startCreate}>Crear registro</Button>}
        />
      )}

      {selected === 'comunas' ? (
        <div className="space-y-6">
          {communeGroups.map((group) => (
            <section key={group.region} className="space-y-3">
              <div className="flex items-center justify-between gap-3">
                <div>
                  <h3 className="font-display text-base font-semibold text-ink">{group.region}</h3>
                  <p className="text-xs text-muted">
                    {group.items.length} comuna{group.items.length === 1 ? '' : 's'}
                  </p>
                </div>
                <Badge tone="info">{group.items.length}</Badge>
              </div>
              <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
                {group.items.map((item) => (
                  <Card key={item.id} className="flex items-center justify-between gap-2 p-3">
                    <p className="truncate text-sm font-medium text-ink">{item.name ?? item.text}</p>
                    <div className="flex shrink-0 gap-0.5">
                      <Button
                        variant="ghost"
                        size="icon"
                        className="h-8 w-8"
                        aria-label="Editar"
                        onClick={() => startEdit(item)}
                      >
                        <Pencil className="h-3.5 w-3.5" />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        className="h-8 w-8 text-danger"
                        aria-label="Eliminar"
                        onClick={() =>
                          confirm({
                            title: 'Desactivar comuna',
                            description:
                              'La comuna dejará de aparecer en los catálogos. Si está en uso, no se podrá eliminar.',
                            confirmLabel: 'Desactivar',
                            tone: 'danger',
                            onConfirm: () => remove.mutate(item.id),
                          })
                        }
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </Button>
                    </div>
                  </Card>
                ))}
              </div>
            </section>
          ))}
        </div>
      ) : (
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
          {list.data?.map((item) => (
            <Card key={item.id} className="flex items-start justify-between gap-3 p-4">
              <div className="min-w-0">
                <p className="truncate text-sm font-semibold text-ink">{item.name ?? item.text}</p>
                <div className="mt-1.5 flex flex-wrap gap-1.5">
                  {selected === 'instituciones' && item.type && (
                    <Badge tone="primary">{institutionTypeLabel[item.type as InstitutionType]}</Badge>
                  )}
                  {selected === 'instituciones' &&
                    item.domains?.map((domain) => (
                      <span
                        key={domain}
                        className="rounded-full bg-paper-2 px-2 py-0.5 text-[10px] font-medium text-muted"
                      >
                        {domain}
                      </span>
                    ))}
                  {selected === 'etiquetas' && item.targetRole && (
                    <Badge tone="neutral">
                      {item.targetRole === 'Estudiante' ? 'Estudiante' : 'Empleador'}
                    </Badge>
                  )}
                  {selected === 'etiquetas' && item.type && (
                    <Badge
                      tone={
                        item.type === 'Negativa'
                          ? 'danger'
                          : item.type === 'Positiva'
                            ? 'success'
                            : 'neutral'
                      }
                    >
                      {tagTypeLabel[item.type as TagType]}
                    </Badge>
                  )}
                </div>
              </div>
              <div className="flex shrink-0 gap-1">
                <Button variant="ghost" size="icon" aria-label="Editar" onClick={() => startEdit(item)}>
                  <Pencil className="h-4 w-4" />
                </Button>
                <Button
                  variant="ghost"
                  size="icon"
                  className="text-danger"
                  aria-label="Eliminar"
                  onClick={() =>
                    confirm({
                      title: 'Desactivar registro',
                      description:
                        'El registro dejará de aparecer en los catálogos. Si está en uso, no se podrá eliminar.',
                      confirmLabel: 'Desactivar',
                      tone: 'danger',
                      onConfirm: () => remove.mutate(item.id),
                    })
                  }
                >
                  <Trash2 className="h-4 w-4" />
                </Button>
              </div>
            </Card>
          ))}
        </div>
      )}

      <Modal
        open={open}
        onOpenChange={setOpen}
        title={editing ? `Editar ${meta.label.toLowerCase()}` : `Nuevo registro en ${meta.label.toLowerCase()}`}
        footer={
          <>
            <Button variant="outline" onClick={() => setOpen(false)}>
              Cancelar
            </Button>
            <Button loading={save.isPending} onClick={() => save.mutate()}>
              {editing ? 'Guardar cambios' : 'Crear registro'}
            </Button>
          </>
        }
      >
        <div className="space-y-4">
          <Field
            label={selected === 'etiquetas' ? 'Texto de la etiqueta' : 'Nombre'}
            htmlFor="catalog-name"
          >
            <Input
              id="catalog-name"
              value={form.name}
              onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))}
            />
          </Field>

          {selected === 'comunas' && (
            <Field label="Región" htmlFor="catalog-region">
              <Select
                id="catalog-region"
                value={form.region}
                onChange={(event) => setForm((current) => ({ ...current, region: event.target.value }))}
              >
                <option value="">Selecciona una región</option>
                {(regions.data ?? []).map((region) => (
                  <option key={region} value={region}>
                    {region}
                  </option>
                ))}
              </Select>
            </Field>
          )}

          {selected === 'instituciones' && (
            <>
              <Field label="Tipo de institución" htmlFor="catalog-institution-type">
                <Select
                  id="catalog-institution-type"
                  value={form.institutionType}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      institutionType: event.target.value as InstitutionType,
                    }))
                  }
                >
                  {(Object.keys(institutionTypeLabel) as InstitutionType[]).map((type) => (
                    <option key={type} value={type}>
                      {institutionTypeLabel[type]}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field
                label="Dominios institucionales"
                htmlFor="catalog-domains"
                hint="Separados por coma o espacio. Ej: udec.cl, alumnos.udec.cl"
              >
                <Input
                  id="catalog-domains"
                  value={form.domains}
                  onChange={(event) => setForm((current) => ({ ...current, domains: event.target.value }))}
                />
              </Field>
            </>
          )}

          {selected === 'etiquetas' && (
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Rol objetivo" htmlFor="catalog-target-role">
                <Select
                  id="catalog-target-role"
                  value={form.targetRole}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      targetRole: event.target.value as TagTargetRole,
                    }))
                  }
                >
                  <option value="Estudiante">Estudiante</option>
                  <option value="Empleador">Empleador</option>
                </Select>
              </Field>
              <Field label="Tipo de etiqueta" htmlFor="catalog-tag-type">
                <Select
                  id="catalog-tag-type"
                  value={form.tagType}
                  onChange={(event) =>
                    setForm((current) => ({ ...current, tagType: event.target.value as TagType }))
                  }
                >
                  {(Object.keys(tagTypeLabel) as TagType[]).map((type) => (
                    <option key={type} value={type}>
                      {tagTypeLabel[type]}
                    </option>
                  ))}
                </Select>
              </Field>
            </div>
          )}
        </div>
      </Modal>

      {dialog}
    </div>
  )
}
