import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  AlertTriangle,
  BadgeCheck,
  Camera,
  Check,
  Clock3,
  Download,
  FileText,
  GraduationCap,
  Loader2,
  Pencil,
  Save,
  ShieldCheck,
  Sparkles,
  Trash2,
  Upload,
  UserRound,
} from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { toast } from 'sonner'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError, openAuthenticatedFile } from '@/lib/api'
import { cn } from '@/lib/cn'
import { dayNames, employerTypeLabel } from '@/lib/format'
import { formatRut, isValidPhone, isValidRut } from '@/lib/validation'
import type {
  AvailabilityItem,
  CommuneOption,
  EmployerMe,
  Institution,
  NamedItem,
  StudentMe,
} from '@/lib/types'
import { RegionCommuneFields } from '@/components/RegionCommuneFields'
import {
  Alert,
  Badge,
  Button,
  Card,
  Field,
  Input,
  PageLoader,
  PickerInput,
  Select,
  SectionHeader,
  Textarea,
} from '@/components/ui'
import { PhotoLightbox, ReputationBlock } from '@/components/domain'
import { DemoCodeModal } from '@/components/DemoCodeModal'
import { SkillPicker } from '@/components/SkillPicker'
import { StudentHeaderCard } from '@/components/StudentHeaderCard'

interface StudentFormValues {
  firstName: string
  lastName: string
  phone: string
  institutionId: string
  careerId: string
  communeId: string
  certificateFolio: string
  biography: string
  categoryIds: string[]
  languageIds: string[]
}

function serializeStudentForm(values: StudentFormValues, availability: AvailabilityItem[]) {
  return JSON.stringify({
    ...values,
    categoryIds: [...values.categoryIds].sort(),
    languageIds: [...values.languageIds].sort(),
    availability: availability
      .map(({ dayOfWeek, startTime, endTime }) => ({ dayOfWeek, startTime, endTime }))
      .sort(
        (left, right) =>
          left.dayOfWeek - right.dayOfWeek ||
          left.startTime.localeCompare(right.startTime) ||
          left.endTime.localeCompare(right.endTime),
      ),
  })
}

export function ProfilePage() {
  const { user } = useAuth()
  if (!user) return null
  if (user.role === 'Estudiante') return <StudentProfile />
  if (user.role === 'Empleador') return <EmployerProfile />
  return (
    <Alert tone="info" title="Los administradores no tienen perfil público">
      Usa el panel de administración para gestionar la plataforma.
    </Alert>
  )
}

/* -------------------------------- Estudiante ------------------------------- */

function StudentProfile() {
  const queryClient = useQueryClient()
  const me = useQuery({
    queryKey: ['student-me'],
    queryFn: async () => (await api.get<StudentMe>('/students/me')).data,
  })

  if (me.isLoading) return <PageLoader />
  if (me.isError || !me.data) {
    return <Alert tone="danger">No pudimos cargar tu perfil. Recarga la página e inténtalo de nuevo.</Alert>
  }

  return <StudentProfileForm profile={me.data} onSaved={() => queryClient.invalidateQueries({ queryKey: ['student-me'] })} />
}

function StudentProfileForm({ profile, onSaved }: { profile: StudentMe; onSaved: () => void }) {
  const queryClient = useQueryClient()
  const photoInput = useRef<HTMLInputElement>(null)
  const certificateInput = useRef<HTMLInputElement>(null)
  const [verificationCode, setVerificationCode] = useState('')
  const [verificationRequested, setVerificationRequested] = useState(false)
  const [verificationDemoCode, setVerificationDemoCode] = useState<string | null>(null)
  const [verificationDemoOpen, setVerificationDemoOpen] = useState(false)
  const [folioEditing, setFolioEditing] = useState(false)
  const [photoOpen, setPhotoOpen] = useState(false)

  const institutions = useQuery({
    queryKey: ['catalogs', 'instituciones'],
    queryFn: async () => (await api.get<Institution[]>('/catalogs/instituciones')).data,
  })
  const careers = useQuery({
    queryKey: ['catalogs', 'carreras'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/carreras')).data,
  })
  const communes = useQuery({
    queryKey: ['catalogs', 'comunas'],
    queryFn: async () => (await api.get<CommuneOption[]>('/catalogs/comunas')).data,
  })
  const categories = useQuery({
    queryKey: ['catalogs', 'categorias'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/categorias')).data,
  })
  const languages = useQuery({
    queryKey: ['catalogs', 'idiomas'],
    queryFn: async () => (await api.get<NamedItem[]>('/catalogs/idiomas')).data,
  })

  const initialValues: StudentFormValues = {
    firstName: profile.firstName,
    lastName: profile.lastName,
    phone: profile.phone ?? '',
    institutionId: profile.institutionId,
    careerId: profile.careerId,
    communeId: profile.communeId ?? '',
    certificateFolio: profile.certificateFolio ?? '',
    biography: profile.biography ?? '',
    categoryIds: profile.categories.map((item) => item.id),
    languageIds: profile.languages.map((item) => item.id),
  }

  const [values, setValues] = useState<StudentFormValues>(initialValues)
  const [availability, setAvailability] = useState<AvailabilityItem[]>(profile.availabilities)
  const [baseline, setBaseline] = useState(() =>
    serializeStudentForm(initialValues, profile.availabilities),
  )

  useEffect(() => {
    const nextValues: StudentFormValues = {
      firstName: profile.firstName,
      lastName: profile.lastName,
      phone: profile.phone ?? '',
      institutionId: profile.institutionId,
      careerId: profile.careerId,
      communeId: profile.communeId ?? '',
      certificateFolio: profile.certificateFolio ?? '',
      biography: profile.biography ?? '',
      categoryIds: profile.categories.map((item) => item.id),
      languageIds: profile.languages.map((item) => item.id),
    }

    setValues(nextValues)
    setAvailability(profile.availabilities)
    setBaseline(serializeStudentForm(nextValues, profile.availabilities))
  }, [profile])

  const currentSnapshot = useMemo(
    () => serializeStudentForm(values, availability),
    [values, availability],
  )
  const isDirty = currentSnapshot !== baseline

  const set = (key: keyof typeof values, value: string | string[]) =>
    setValues((current) => ({ ...current, [key]: value }))

  const toggle = (key: 'categoryIds' | 'languageIds', id: string) =>
    setValues((current) => {
      const list = current[key]
      if (list.includes(id)) {
        return { ...current, [key]: list.filter((item) => item !== id) }
      }
      if (key === 'categoryIds' && list.length >= 3) {
        toast.error('Puedes seleccionar hasta 3 habilidades.')
        return current
      }
      if (key === 'languageIds' && list.length >= 3) {
        toast.error('Puedes seleccionar hasta 3 idiomas.')
        return current
      }
      return { ...current, [key]: [...list, id] }
    })

  const save = useMutation({
    mutationFn: async () => {
      if (!isValidPhone(values.phone)) {
        throw new Error('Ingresa un teléfono chileno válido, por ejemplo +56 9 1234 5678.')
      }
      const { data } = await api.put<StudentMe>('/students/me', {
        firstName: values.firstName.trim(),
        lastName: values.lastName.trim(),
        phone: values.phone.trim(),
        institutionId: values.institutionId,
        careerId: values.careerId,
        communeId: values.communeId || null,
        certificateFolio: values.certificateFolio || null,
        biography: values.biography || null,
        categoryIds: values.categoryIds,
        languageIds: values.languageIds,
      })

      await api.put('/students/me/availability', {
        items: availability.map((item) => ({
          dayOfWeek: item.dayOfWeek,
          startTime: item.startTime.length === 5 ? `${item.startTime}:00` : item.startTime,
          endTime: item.endTime.length === 5 ? `${item.endTime}:00` : item.endTime,
        })),
      })

      return data
    },
    onSuccess: () => {
      toast.success('Perfil y disponibilidad guardados.')
      setFolioEditing(false)
      setBaseline(serializeStudentForm(values, availability))
      onSaved()
      queryClient.invalidateQueries({ queryKey: ['dashboard-offers'] })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const upload = useMutation({
    mutationFn: async ({ kind, file }: { kind: 'photo' | 'certificate'; file: File }) => {
      const form = new FormData()
      form.append('file', file)
      return api.post(`/students/me/${kind}`, form, {
        headers: { 'Content-Type': 'multipart/form-data' },
      })
    },
    onSuccess: (_data, variables) => {
      toast.success(variables.kind === 'photo' ? 'Foto actualizada.' : 'Certificado actualizado.')
      void queryClient.invalidateQueries({ queryKey: ['student-me'] })
      void queryClient.invalidateQueries({ queryKey: ['file-url'] })
      onSaved()
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const requestStudentVerification = useMutation({
    mutationFn: async () => {
      const { data } = await api.post<{ demoCode?: string | null }>('/students/me/verification')
      return data
    },
    onSuccess: (data) => {
      setVerificationRequested(true)
      setVerificationCode('')
      setVerificationDemoCode(data.demoCode ?? null)
      setVerificationDemoOpen(Boolean(data.demoCode))
      toast.success('Código enviado a tu correo institucional.')
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const confirmStudentVerification = useMutation({
    mutationFn: async () =>
      api.post('/students/me/verification/confirm', { code: verificationCode }),
    onSuccess: () => {
      toast.success('Condición de estudiante verificada.')
      setVerificationRequested(false)
      setVerificationCode('')
      setVerificationDemoCode(null)
      void queryClient.invalidateQueries({ queryKey: ['student-me'] })
    },
    onError: (err) => toast.error(getApiError(err).message),
  })

  const uploadingKind = upload.isPending ? upload.variables?.kind ?? null : null

  const completion = useMemo(() => {
    const checks = [
      !!values.biography,
      values.categoryIds.length > 0,
      availability.length > 0,
      !!profile.photoFileId,
      !!profile.certificateFileId,
    ]
    return Math.round((checks.filter(Boolean).length / checks.length) * 100)
  }, [values, availability, profile])

  const handleFile = (kind: 'photo' | 'certificate', input: HTMLInputElement) => {
    const file = input.files?.[0]
    input.value = ''
    if (!file || upload.isPending) return
    if (kind === 'photo' && !['image/jpeg', 'image/png'].includes(file.type)) {
      toast.error('La foto debe ser JPG o PNG.')
      return
    }
    if (kind === 'certificate' && !['application/pdf', 'image/jpeg', 'image/png'].includes(file.type)) {
      toast.error('El certificado debe ser PDF, JPG o PNG.')
      return
    }
    upload.mutate({ kind, file })
  }

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Mi perfil"
        title="Tu carta de presentación"
        description="Un perfil completo y correo verificado aumenta tus posibilidades de recibir propuestas directas."
        action={
          <Badge tone={completion === 100 ? 'success' : 'warn'}>{completion}% completo</Badge>
        }
      />

      {profile.isFlagged && (
        <Alert tone="warn" title="Perfil en revisión">
          {profile.flagReason ?? 'El equipo de Puente está revisando tu cuenta.'}
        </Alert>
      )}
      {profile.reputation.isRestricted && (
        <Alert tone="danger" title="Reputación restringida">
          {profile.reputation.restrictionMessage}
        </Alert>
      )}

      <div className="grid gap-6 lg:grid-cols-[1.55fr_0.85fr]">
        <div className="space-y-6">
          <StudentHeaderCard
            photoFileId={profile.photoFileId}
            name={`${profile.firstName} ${profile.lastName}`}
            displayName={`${profile.firstName} ${profile.lastName.charAt(0)}.`}
            badges={
              profile.studentVerifiedAt ? (
                <Badge tone="success">
                  <BadgeCheck className="h-3.5 w-3.5" /> Condición de estudiante verificada
                </Badge>
              ) : (
                <Badge tone="warn">
                  <ShieldCheck className="h-3.5 w-3.5" /> Verificación de estudiante pendiente
                </Badge>
              )
            }
            career={profile.career}
            institution={profile.institution}
            commune={profile.commune}
            reputation={profile.reputation}
            categories={profile.categories}
            languages={profile.languages}
            onPhotoClick={profile.photoFileId ? () => setPhotoOpen(true) : undefined}
            photoAction={
              <>
                <button
                  type="button"
                  onClick={() => photoInput.current?.click()}
                  disabled={upload.isPending}
                  className="absolute -bottom-1 -right-1 flex h-8 w-8 items-center justify-center rounded-full border border-line bg-surface text-primary shadow-sm transition hover:bg-primary-soft disabled:cursor-not-allowed disabled:opacity-60"
                  aria-label="Cambiar foto"
                >
                  {uploadingKind === 'photo' ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <Camera className="h-4 w-4" />
                  )}
                </button>
                <input
                  ref={photoInput}
                  type="file"
                  accept="image/jpeg,image/png"
                  className="hidden"
                  onChange={(event) => handleFile('photo', event.currentTarget)}
                />
              </>
            }
          />
          <p className="-mt-3 text-xs text-muted">
            La foto es privada y solo se muestra a empleadores cuando aceptas una propuesta de
            conexión. Formatos JPG o PNG, máximo 10 MB.
          </p>

          <form
            onSubmit={(event) => {
              event.preventDefault()
              if (!isDirty) return
              save.mutate()
            }}
            className="space-y-6"
          >
            <Card className="space-y-4 p-5 sm:p-6">
              <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Datos personales</p>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label="Nombre" htmlFor="firstName">
                  <Input
                    id="firstName"
                    required
                    value={values.firstName}
                    onChange={(event) => set('firstName', event.target.value)}
                  />
                </Field>
                <Field label="Apellido" htmlFor="lastName">
                  <Input
                    id="lastName"
                    required
                    value={values.lastName}
                    onChange={(event) => set('lastName', event.target.value)}
                  />
                </Field>
              </div>
              <Field label="Correo institucional" htmlFor="email" hint="No modificable.">
                <Input id="email" value={profile.email} disabled />
              </Field>
              <Field label="Teléfono" htmlFor="phone" hint="Formato chileno: +56 9 1234 5678">
                <Input
                  id="phone"
                  required
                  value={values.phone}
                  onChange={(event) => set('phone', event.target.value)}
                />
              </Field>
              <RegionCommuneFields
                communes={communes.data}
                communeId={values.communeId}
                onCommuneChange={(communeId) => set('communeId', communeId)}
              />
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label="Institución" htmlFor="institutionId">
                  <Select
                    id="institutionId"
                    required
                    value={values.institutionId}
                    onChange={(event) => set('institutionId', event.target.value)}
                  >
                    {institutions.data?.map((item) => (
                      <option key={item.id} value={item.id}>
                        {item.name}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field label="Carrera" htmlFor="careerId">
                  <Select
                    id="careerId"
                    required
                    value={values.careerId}
                    onChange={(event) => set('careerId', event.target.value)}
                  >
                    {careers.data?.map((item) => (
                      <option key={item.id} value={item.id}>
                        {item.name}
                      </option>
                    ))}
                  </Select>
                </Field>
              </div>
              <Field
                label="Presentación"
                htmlFor="biography"
                hint="Cuéntales a los empleadores qué sabes hacer y cómo trabajas. No incluyas correo, teléfono ni redes sociales."
              >
                <Textarea
                  id="biography"
                  maxLength={1200}
                  className="min-h-32"
                  placeholder="Soy estudiante de… Me interesa…"
                  value={values.biography}
                  onChange={(event) => set('biography', event.target.value)}
                />
              </Field>
              <p className="text-xs text-muted">{values.biography.length}/1200 caracteres</p>
            </Card>

            <Card className="space-y-5 p-5 sm:p-6">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Habilidades</p>
                <p className="mt-1 text-xs text-muted">
                  Selecciona hasta 3 habilidades que domines.
                </p>
              </div>
              <SkillPicker
                items={categories.data ?? []}
                selected={values.categoryIds}
                onToggle={(id) => toggle('categoryIds', id)}
              />
              <div className="border-t border-line pt-4">
                <div>
                  <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">
                    Idiomas
                  </p>
                  <p className="mt-1 text-xs text-muted">
                    Selecciona los idiomas secundarios que domines.
                  </p>
                </div>
                <div className="mt-3 flex flex-wrap gap-2">
                  {languages.data?.map((item) => {
                    const active = values.languageIds.includes(item.id)
                    return (
                      <button
                        key={item.id}
                        type="button"
                        onClick={() => toggle('languageIds', item.id)}
                        className={cn(
                          'inline-flex items-center gap-1.5 rounded-full border px-3 py-1.5 text-xs font-semibold transition',
                          active
                            ? 'border-info bg-info-soft text-info'
                            : 'border-line bg-surface text-ink-soft hover:border-primary/40',
                        )}
                      >
                        {active && <Check className="h-3 w-3" />}
                        {item.name}
                      </button>
                    )
                  })}
                </div>
              </div>
            </Card>

          <Card className="space-y-4 p-5 sm:p-6">
            <div className="flex items-center justify-between">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Disponibilidad</p>
                <p className="mt-1 text-xs text-muted">
                  Los empleadores te encontrarán según tus bloques horarios.
                </p>
              </div>
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() =>
                  setAvailability((current) => [
                    ...current,
                    { dayOfWeek: 1, startTime: '09:00', endTime: '13:00' },
                  ])
                }
              >
                <Clock3 className="h-4 w-4" /> Agregar bloque
              </Button>
            </div>

            {!availability.length && (
              <div className="rounded-2xl bg-paper px-4 py-6 text-center text-sm text-muted">
                Aún no declaras disponibilidad. Agrega al menos un bloque para aparecer en las
                búsquedas.
              </div>
            )}

            {availability.map((row, index) => (
              <div
                key={index}
                className="grid items-end gap-3 rounded-2xl border border-line p-3 sm:grid-cols-[1fr_1fr_1fr_auto]"
              >
                <Field label="Día">
                  <Select
                    value={row.dayOfWeek}
                    onChange={(event) =>
                      setAvailability((current) =>
                        current.map((item, itemIndex) =>
                          itemIndex === index ? { ...item, dayOfWeek: Number(event.target.value) } : item,
                        ),
                      )
                    }
                  >
                    {dayNames.map((day, dayIndex) => (
                      <option key={day} value={dayIndex + 1}>
                        {day}
                      </option>
                    ))}
                  </Select>
                </Field>
                <Field label="Desde">
                  <PickerInput
                    type="time"
                    value={row.startTime.slice(0, 5)}
                    onChange={(event) =>
                      setAvailability((current) =>
                        current.map((item, itemIndex) =>
                          itemIndex === index ? { ...item, startTime: event.target.value } : item,
                        ),
                      )
                    }
                  />
                </Field>
                <Field label="Hasta">
                  <PickerInput
                    type="time"
                    value={row.endTime.slice(0, 5)}
                    onChange={(event) =>
                      setAvailability((current) =>
                        current.map((item, itemIndex) =>
                          itemIndex === index ? { ...item, endTime: event.target.value } : item,
                        ),
                      )
                    }
                  />
                </Field>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  className="text-danger"
                  aria-label="Eliminar bloque"
                  onClick={() => setAvailability((current) => current.filter((_, i) => i !== index))}
                >
                  <Trash2 className="h-4 w-4" />
                </Button>
              </div>
            ))}

          </Card>

            {isDirty && (
              <Button type="submit" size="lg" className="w-full" loading={save.isPending}>
                <Save className="h-4 w-4" /> Guardar perfil y disponibilidad
              </Button>
            )}
          </form>
        </div>

        <aside className="space-y-5">
          {!profile.studentVerifiedAt && (
            <Card className="p-5">
              <h2 className="flex items-center gap-2 font-display text-lg font-semibold text-ink">
                <ShieldCheck className="h-5 w-5 text-primary" /> Verificación de estudiante
              </h2>

              <p className="mt-3 text-sm text-muted">
                Envía un código a <strong className="text-ink-soft">{profile.email}</strong> para
                confirmar que controlas tu correo institucional.
              </p>
              <Button
                type="button"
                variant="outline"
                className="mt-4 w-full"
                loading={requestStudentVerification.isPending}
                onClick={() => requestStudentVerification.mutate()}
              >
                <ShieldCheck className="h-4 w-4" />
                {verificationRequested ? 'Reenviar código' : 'Enviar código'}
              </Button>

              {verificationRequested && (
                <div className="mt-4 space-y-3">
                  <Field label="Código de verificación" htmlFor="studentVerificationCode">
                    <Input
                      id="studentVerificationCode"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      placeholder="000000"
                      maxLength={6}
                      value={verificationCode}
                      onChange={(event) =>
                        setVerificationCode(event.target.value.replace(/\D/g, '').slice(0, 6))
                      }
                      className="text-center text-2xl font-semibold tracking-[0.35em]"
                    />
                  </Field>
                  <Button
                    type="button"
                    className="w-full"
                    loading={confirmStudentVerification.isPending}
                    disabled={verificationCode.length !== 6}
                    onClick={() => confirmStudentVerification.mutate()}
                  >
                    Verificar condición
                  </Button>
                  {verificationDemoCode && (
                    <Button
                      type="button"
                      variant="ghost"
                      size="sm"
                      className="w-full"
                      onClick={() => setVerificationDemoOpen(true)}
                    >
                      Ver código de demostración
                    </Button>
                  )}
                </div>
              )}
            </Card>
          )}

          <Card className="p-5">
            <h2 className="flex items-center gap-2 font-display text-lg font-semibold text-ink">
              <GraduationCap className="h-5 w-5 text-primary" /> Certificado de alumno regular
            </h2>
            {profile.certificateFileId ? (
              <div className="mt-4 rounded-2xl border border-line bg-paper p-4">
                <div className="flex items-center gap-3">
                  <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-success-soft text-success">
                    <FileText className="h-5 w-5" />
                  </span>
                  <div>
                    <p className="text-sm font-semibold text-ink">Certificado cargado</p>
                  </div>
                </div>
                <Button
                  variant="outline"
                  size="sm"
                  className="mt-3 w-full"
                  onClick={() => openAuthenticatedFile(profile.certificateFileId!, 'certificado')}
                >
                  <Download className="h-4 w-4" /> Descargar
                </Button>
              </div>
            ) : (
              <p className="mt-3 rounded-2xl bg-accent-soft px-4 py-3 text-xs text-[#7a5208]">
                Aún no has subido tu certificado. Es necesario para validar tu condición de alumno
                regular.
              </p>
            )}
            <div className="mt-4 flex flex-col gap-1.5">
              <div className="flex items-center justify-between gap-2">
                <label htmlFor="certificateFolio" className="text-sm font-semibold text-ink">
                  Folio del certificado
                </label>
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  className="h-8 px-2 text-xs"
                  onClick={() => setFolioEditing((value) => !value)}
                >
                  {folioEditing ? (
                    <Check className="h-3.5 w-3.5" />
                  ) : (
                    <Pencil className="h-3.5 w-3.5" />
                  )}
                  {folioEditing ? 'Listo' : 'Editar'}
                </Button>
              </div>
              <Input
                id="certificateFolio"
                maxLength={120}
                value={values.certificateFolio}
                readOnly={!folioEditing}
                onChange={(event) => set('certificateFolio', event.target.value)}
                className={folioEditing ? undefined : 'bg-paper text-muted'}
              />
              <p className="text-xs text-muted">No incluyas datos de contacto en el folio.</p>
            </div>
            <input
              ref={certificateInput}
              type="file"
              accept="application/pdf,image/jpeg,image/png"
              className="hidden"
              onChange={(event) => handleFile('certificate', event.currentTarget)}
            />
            <Button
              variant="outline"
              className="mt-3 w-full"
              loading={uploadingKind === 'certificate'}
              disabled={upload.isPending && uploadingKind !== 'certificate'}
              onClick={() => certificateInput.current?.click()}
            >
              <Upload className="h-4 w-4" />
              {profile.certificateFileId ? 'Reemplazar archivo' : 'Subir certificado'}
            </Button>
            <p className="mt-2 text-[11px] text-muted">Máximo 15 MB (PDF, JPG o PNG).</p>
          </Card>

          <Card className="p-5">
            <h2 className="flex items-center gap-2 font-display text-lg font-semibold text-ink">
              <Sparkles className="h-5 w-5 text-accent" /> Reputación
            </h2>
            <div className="mt-4">
              <ReputationBlock reputation={profile.reputation} />
            </div>
          </Card>

          <Card className="p-5">
            <h2 className="flex items-center gap-2 font-display text-base font-semibold text-ink">
              <UserRound className="h-4 w-4 text-primary" /> Datos de contacto
            </h2>
            <dl className="mt-3 space-y-2 text-sm">
              <div className="flex items-center justify-between gap-3">
                <dt className="text-muted">Correo</dt>
                <dd className="truncate font-medium text-ink">{profile.email}</dd>
              </div>
              <div className="flex items-center justify-between gap-3">
                <dt className="text-muted">Teléfono</dt>
                <dd className="font-medium text-ink">{profile.phone ?? 'No registrado'}</dd>
              </div>
            </dl>
            <p className="mt-3 flex items-start gap-2 rounded-2xl bg-paper px-3 py-2 text-[11px] text-muted">
              <AlertTriangle className="mt-0.5 h-3.5 w-3.5 shrink-0" />
              Estos datos solo se revelan a empleadores cuando aceptas una propuesta o has sido seleccionado en una oferta.
            </p>
          </Card>
        </aside>
      </div>

      <DemoCodeModal
        open={verificationDemoOpen}
        onOpenChange={setVerificationDemoOpen}
        code={verificationDemoCode}
        onUseCode={(value) => {
          setVerificationCode(value)
          setVerificationDemoOpen(false)
        }}
      />

      <PhotoLightbox
        fileId={profile.photoFileId}
        name={`${profile.firstName} ${profile.lastName}`}
        open={photoOpen}
        onOpenChange={setPhotoOpen}
      />
    </div>
  )
}

/* -------------------------------- Empleador -------------------------------- */

const emptyEmployerForm = {
  phone: '',
  rut: '',
  firstName: '',
  lastName: '',
  businessName: '',
  legalName: '',
  communeId: '',
}

function EmployerProfile() {
  const queryClient = useQueryClient()
  const me = useQuery({
    queryKey: ['employer-me'],
    queryFn: async () => (await api.get<EmployerMe>('/employers/me')).data,
  })
  const communes = useQuery({
    queryKey: ['catalogs', 'comunas'],
    queryFn: async () => (await api.get<CommuneOption[]>('/catalogs/comunas')).data,
  })

  const [values, setValues] = useState(emptyEmployerForm)

  useEffect(() => {
    if (!me.data) return
    setValues({
      phone: me.data.phone ?? '',
      rut: formatRut(me.data.rut),
      firstName: me.data.firstName ?? '',
      lastName: me.data.lastName ?? '',
      businessName: me.data.businessName ?? '',
      legalName: me.data.legalName ?? '',
      communeId: me.data.communeId ?? '',
    })
  }, [me.data])

  const update = useMutation({
    mutationFn: async () => {
      if (!isValidRut(values.rut)) throw new Error('Ingresa un RUT válido, por ejemplo 12.345.678-5.')
      if (!isValidPhone(values.phone)) throw new Error('Ingresa un teléfono chileno válido.')
      const { data } = await api.put<EmployerMe>('/employers/me', {
        phone: values.phone.trim(),
        rut: values.rut,
        firstName: values.firstName.trim() || null,
        lastName: values.lastName.trim() || null,
        businessName: values.businessName.trim() || null,
        legalName: values.legalName.trim() || null,
        communeId: values.communeId || null,
      })
      return data
    },
    onSuccess: () => {
      toast.success('Perfil actualizado.')
      queryClient.invalidateQueries({ queryKey: ['employer-me'] })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  if (me.isLoading) return <PageLoader />
  if (me.isError || !me.data) {
    return <Alert tone="danger">No pudimos cargar tu perfil. Recarga la página e inténtalo de nuevo.</Alert>
  }

  const profile = me.data
  const isCompany = profile.type === 'Empresa'
  const displayName =
    profile.businessName ??
    [profile.firstName, profile.lastName].filter(Boolean).join(' ') ??
    profile.email

  return (
    <div className="space-y-6">
      <SectionHeader
        eyebrow="Mi perfil"
        title="Datos del empleador"
        description="Tus datos de contacto no son visibles para los estudiantes."
      />

      {profile.isFlagged && (
        <Alert tone="warn" title="Cuenta en revisión">
          {profile.flagReason ?? 'El equipo de Puente está revisando tu cuenta.'}
        </Alert>
      )}

      <div className="grid gap-6 lg:grid-cols-[1.5fr_0.9fr]">
        <form
          onSubmit={(event) => {
            event.preventDefault()
            update.mutate()
          }}
          className="space-y-6"
        >
          <Card className="space-y-4 p-5 sm:p-6">
            <div className="flex items-center justify-between gap-3">
              <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Identificación</p>
              <Badge tone="primary">{employerTypeLabel[profile.type]}</Badge>
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="RUT" htmlFor="rut">
                <Input
                  id="rut"
                  required
                  value={values.rut}
                  onChange={(event) => setValues((current) => ({ ...current, rut: formatRut(event.target.value) }))}
                />
              </Field>
            </div>
            <RegionCommuneFields
              communes={communes.data}
              communeId={values.communeId}
              onCommuneChange={(communeId) =>
                setValues((current) => ({ ...current, communeId }))
              }
            />

            {isCompany ? (
              <div className="grid gap-4 sm:grid-cols-2">
                <Field
                  label="Nombre de fantasía"
                  htmlFor="businessName"
                  hint="No incluyas correo, teléfono ni redes sociales."
                >
                  <Input
                    id="businessName"
                    value={values.businessName}
                    onChange={(event) =>
                      setValues((current) => ({ ...current, businessName: event.target.value }))
                    }
                  />
                </Field>
                <Field
                  label="Razón social"
                  htmlFor="legalName"
                  hint="No incluyas correo, teléfono ni redes sociales."
                >
                  <Input
                    id="legalName"
                    value={values.legalName}
                    onChange={(event) =>
                      setValues((current) => ({ ...current, legalName: event.target.value }))
                    }
                  />
                </Field>
              </div>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label="Nombre" htmlFor="firstName">
                  <Input
                    id="firstName"
                    value={values.firstName}
                    onChange={(event) =>
                      setValues((current) => ({ ...current, firstName: event.target.value }))
                    }
                  />
                </Field>
                <Field label="Apellido" htmlFor="lastName">
                  <Input
                    id="lastName"
                    value={values.lastName}
                    onChange={(event) =>
                      setValues((current) => ({ ...current, lastName: event.target.value }))
                    }
                  />
                </Field>
              </div>
            )}

            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Teléfono" htmlFor="phone" hint="Formato chileno: +56 9 1234 5678">
                <Input
                  id="phone"
                  required
                  value={values.phone}
                  onChange={(event) => setValues((current) => ({ ...current, phone: event.target.value }))}
                />
              </Field>
              <Field label="Correo de la cuenta" htmlFor="email" hint="No se puede modificar aquí.">
                <Input id="email" value={profile.email} disabled />
              </Field>
            </div>
          </Card>

          <div className="flex justify-end">
            <Button type="submit" size="lg" loading={update.isPending}>
              <Save className="h-4 w-4" /> Guardar cambios
            </Button>
          </div>
        </form>

        <aside className="space-y-5">
          <Card className="p-5">
            <div className="flex items-center gap-3">
              <span className="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary-soft text-primary">
                <UserRound className="h-6 w-6" />
              </span>
              <div className="min-w-0">
                <p className="truncate font-display text-lg font-semibold text-ink">{displayName}</p>
                <p className="text-xs text-muted">{profile.commune ?? 'Comuna no indicada'}</p>
              </div>
            </div>

          </Card>

          <Card className="p-5">
            <h2 className="flex items-center gap-2 font-display text-lg font-semibold text-ink">
              <Sparkles className="h-5 w-5 text-accent" /> Reputación
            </h2>
            <div className="mt-4">
              <ReputationBlock reputation={profile.reputation} />
            </div>
          </Card>
        </aside>
      </div>
    </div>
  )
}
