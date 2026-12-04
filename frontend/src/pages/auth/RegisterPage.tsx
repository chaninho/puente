import { useMutation, useQuery } from '@tanstack/react-query'
import { ArrowRight, Building2, Check, Eye, EyeOff, GraduationCap } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { toast } from 'sonner'
import { Alert, Button, Card, Checkbox, Field, Input, Select, Spinner } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import { cn } from '@/lib/cn'
import { employerTypeLabel, institutionTypeLabel } from '@/lib/format'
import { formatRut, isValidPhone, isValidRut } from '@/lib/validation'
import {
  isEmailVerificationChallenge,
  type CommuneOption,
  type EmployerType,
  type Institution,
  type NamedItem,
} from '@/lib/types'
import { RegionCommuneFields } from '@/components/RegionCommuneFields'
import { AuthLayout } from './AuthLayout'

type Mode = 'estudiante' | 'empleador'

export function RegisterPage() {
  const [params] = useSearchParams()
  const initialMode: Mode = params.get('tipo') === 'empleador' ? 'empleador' : 'estudiante'
  const [mode, setMode] = useState<Mode>(initialMode)

  return (
    <AuthLayout
      wide
      title="Crea tu cuenta"
      subtitle="Elige tu rol y completa los datos. Solo tomará un par de minutos."
      footer={
        <>
          ¿Ya tienes cuenta?{' '}
          <Link to="/login" className="font-semibold text-primary hover:underline">
            Inicia sesión
          </Link>
        </>
      }
    >
      <div className="mb-6 grid grid-cols-2 gap-2 rounded-full border border-line bg-surface p-1.5">
        {(
          [
            ['estudiante', 'Soy estudiante', <GraduationCap key="g" className="h-4 w-4" />],
            ['empleador', 'Soy empleador', <Building2 key="b" className="h-4 w-4" />],
          ] as const
        ).map(([value, label, icon]) => (
          <button
            key={value}
            type="button"
            onClick={() => setMode(value)}
            className={cn(
              'flex items-center justify-center gap-2 rounded-full px-4 py-2.5 text-sm font-semibold transition',
              mode === value ? 'bg-ink text-white' : 'text-muted hover:text-ink',
            )}
          >
            {icon}
            {label}
          </button>
        ))}
      </div>

      {mode === 'estudiante' ? <StudentRegisterForm /> : <EmployerRegisterForm />}
    </AuthLayout>
  )
}

function useCatalogs() {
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
  return { institutions, careers, communes }
}

function StudentRegisterForm() {
  const { registerStudent } = useAuth()
  const navigate = useNavigate()
  const { institutions, careers, communes } = useCatalogs()
  const [showPassword, setShowPassword] = useState(false)

  const [values, setValues] = useState({
    email: '',
    password: '',
    confirm: '',
    firstName: '',
    lastName: '',
    phone: '',
    institutionId: '',
    careerId: '',
    communeId: '',
    certificateFolio: '',
    adultDeclaration: false,
    acceptTerms: false,
  })

  const selectedInstitution = institutions.data?.find((item) => item.id === values.institutionId)
  const emailDomain = values.email.includes('@') ? values.email.split('@')[1]?.toLowerCase() : ''
  const domainMatches = !!selectedInstitution?.domains.some((domain) => domain.toLowerCase() === emailDomain)

  const set = (key: keyof typeof values, value: string | boolean) =>
    setValues((current) => ({ ...current, [key]: value }))

  const mutation = useMutation({
    mutationFn: async () => {
      if (values.password !== values.confirm) throw new Error('Las contraseñas no coinciden.')
      if (!values.institutionId || !values.careerId) throw new Error('Selecciona institución y carrera.')
      if (!isValidPhone(values.phone)) throw new Error('Ingresa un teléfono chileno válido, por ejemplo +56 9 1234 5678.')
      if (!values.adultDeclaration || !values.acceptTerms)
        throw new Error('Debes declarar que eres mayor de edad y aceptar los términos.')

      return registerStudent({
        email: values.email.trim(),
        password: values.password,
        firstName: values.firstName.trim(),
        lastName: values.lastName.trim(),
        phone: values.phone.trim(),
        institutionId: values.institutionId,
        careerId: values.careerId,
        communeId: values.communeId || null,
        certificateFolio: values.certificateFolio || null,
        adultDeclaration: true,
        acceptTerms: true,
      })
    },
    onSuccess: (result) => {
      if (isEmailVerificationChallenge(result)) {
        toast.success('¡Cuenta creada! Revisa tu correo para verificarla.')
        const expiresAt = Date.now() + result.expiresInSeconds * 1000
        navigate(
          `/verificar?email=${encodeURIComponent(result.email)}&expira=${expiresAt}&cooldown=${result.resendCooldownSeconds}`,
          { replace: true },
        )
        return
      }

      toast.success('¡Cuenta creada! Completa tu perfil para empezar.')
      navigate('/app', { replace: true })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const canAutoMatch = useMemo(() => {
    if (!institutions.data || !emailDomain) return null
    return institutions.data.find((item) =>
      item.domains.some((domain) => domain.toLowerCase() === emailDomain),
    )
  }, [institutions.data, emailDomain])

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        mutation.mutate()
      }}
      className="space-y-6"
    >
      <Card className="space-y-4 p-5">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Datos de acceso</p>
        <Field label="Correo institucional" htmlFor="email" hint="Debe pertenecer a una institución registrada.">
          <Input
            id="email"
            type="email"
            required
            placeholder="nombre@institucion.cl"
            value={values.email}
            onChange={(event) => {
              const email = event.target.value
              set('email', email)
              const domain = email.includes('@') ? email.split('@')[1]?.toLowerCase() : ''
              const match = institutions.data?.find((item) =>
                item.domains.some((candidate) => candidate.toLowerCase() === domain),
              )
              if (match) set('institutionId', match.id)
            }}
          />
        </Field>
        {canAutoMatch && (
          <p className="flex items-center gap-2 rounded-xl bg-success-soft px-3 py-2 text-xs font-medium text-success">
            <Check className="h-3.5 w-3.5" /> Detectamos {canAutoMatch.name}. Verifica que sea tu institución.
          </p>
        )}
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Contraseña" htmlFor="password">
            <div className="relative">
              <Input
                id="password"
                type={showPassword ? 'text' : 'password'}
                required
                minLength={8}
                value={values.password}
                onChange={(event) => set('password', event.target.value)}
                className="pr-11"
              />
              <button
                type="button"
                onClick={() => setShowPassword((value) => !value)}
                className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full p-1.5 text-muted hover:text-ink"
                aria-label="Mostrar contraseña"
              >
                {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
              </button>
            </div>
          </Field>
          <Field label="Confirmar contraseña" htmlFor="confirm">
            <Input
              id="confirm"
              type={showPassword ? 'text' : 'password'}
              required
              value={values.confirm}
              onChange={(event) => set('confirm', event.target.value)}
            />
          </Field>
        </div>
      </Card>

      <Card className="space-y-4 p-5">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Sobre ti</p>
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
        <Field label="Teléfono" htmlFor="phone" hint="Formato chileno: +56 9 1234 5678">
          <Input
            id="phone"
            required
            placeholder="+56 9 1234 5678"
            value={values.phone}
            onChange={(event) => set('phone', event.target.value)}
          />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Institución" htmlFor="institutionId">
            {institutions.isLoading ? (
              <Spinner />
            ) : (
              <Select
                id="institutionId"
                required
                value={values.institutionId}
                onChange={(event) => set('institutionId', event.target.value)}
              >
                <option value="">Selecciona…</option>
                {institutions.data?.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.name} · {institutionTypeLabel[item.type]}
                  </option>
                ))}
              </Select>
            )}
          </Field>
          <Field label="Carrera" htmlFor="careerId">
            <Select
              id="careerId"
              required
              value={values.careerId}
              onChange={(event) => set('careerId', event.target.value)}
            >
              <option value="">Selecciona…</option>
              {careers.data?.map((item) => (
                <option key={item.id} value={item.id}>
                  {item.name}
                </option>
              ))}
            </Select>
          </Field>
        </div>
        <RegionCommuneFields
          communes={communes.data}
          communeId={values.communeId}
          onCommuneChange={(communeId) => set('communeId', communeId)}
        />
        <Field
          label="Folio del certificado"
          htmlFor="certificateFolio"
          hint="Opcional. Podrás subir el archivo desde tu perfil."
        >
          <Input
            id="certificateFolio"
            value={values.certificateFolio}
            onChange={(event) => set('certificateFolio', event.target.value)}
          />
        </Field>
        {selectedInstitution && !domainMatches && values.email.includes('@') && (
          <Alert tone="warn">
            El correo no coincide con los dominios de {selectedInstitution.name}:{' '}
            {selectedInstitution.domains.join(', ')}.
          </Alert>
        )}
      </Card>

      <div className="space-y-3">
        <Checkbox
          checked={values.adultDeclaration}
          onChange={(event) => set('adultDeclaration', event.target.checked)}
          label="Declaro que soy mayor de edad"
        />
        <Checkbox
          checked={values.acceptTerms}
          onChange={(event) => set('acceptTerms', event.target.checked)}
          label="Acepto los términos de uso y la política de privacidad"
        />
      </div>

      <Button type="submit" size="lg" className="w-full" loading={mutation.isPending}>
        Crear cuenta de estudiante <ArrowRight className="h-4 w-4" />
      </Button>
    </form>
  )
}

function EmployerRegisterForm() {
  const { registerEmployer } = useAuth()
  const navigate = useNavigate()
  const { communes } = useCatalogs()
  const [showPassword, setShowPassword] = useState(false)

  const [values, setValues] = useState({
    type: 'Empresa' as EmployerType,
    email: '',
    password: '',
    confirm: '',
    phone: '',
    rut: '',
    firstName: '',
    lastName: '',
    businessName: '',
    legalName: '',
    communeId: '',
    adultDeclaration: false,
    acceptTerms: false,
  })

  const set = (key: keyof typeof values, value: string | boolean) =>
    setValues((current) => ({ ...current, [key]: value }))

  const mutation = useMutation({
    mutationFn: async () => {
      if (values.password !== values.confirm) throw new Error('Las contraseñas no coinciden.')
      if (!isValidRut(values.rut)) throw new Error('Ingresa un RUT válido, por ejemplo 12.345.678-5.')
      if (!isValidPhone(values.phone))
        throw new Error('Ingresa un teléfono chileno válido, por ejemplo +56 9 1234 5678.')
      if (values.type === 'Empresa' && !values.businessName.trim())
        throw new Error('Ingresa el nombre de fantasía de la empresa.')
      if (values.type === 'PersonaNatural' && (!values.firstName.trim() || !values.lastName.trim()))
        throw new Error('Ingresa tu nombre y apellido.')
      if (!values.adultDeclaration || !values.acceptTerms)
        throw new Error('Debes declarar que eres mayor de edad y aceptar los términos.')

      return registerEmployer({
        email: values.email.trim(),
        password: values.password,
        phone: values.phone.trim(),
        type: values.type,
        rut: values.rut,
        firstName: values.type === 'PersonaNatural' ? values.firstName.trim() : null,
        lastName: values.type === 'PersonaNatural' ? values.lastName.trim() : null,
        businessName: values.type === 'Empresa' ? values.businessName.trim() : null,
        legalName: values.legalName.trim() || null,
        communeId: values.communeId || null,
        adultDeclaration: true,
        acceptTerms: true,
      })
    },
    onSuccess: (result) => {
      if (isEmailVerificationChallenge(result)) {
        toast.success('¡Cuenta creada! Revisa tu correo para verificarla.')
        const expiresAt = Date.now() + result.expiresInSeconds * 1000
        navigate(
          `/verificar?email=${encodeURIComponent(result.email)}&expira=${expiresAt}&cooldown=${result.resendCooldownSeconds}`,
          { replace: true },
        )
        return
      }

      toast.success('¡Cuenta creada! Ya puedes publicar tu primera oferta.')
      navigate('/app', { replace: true })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        mutation.mutate()
      }}
      className="space-y-6"
    >
      <Card className="space-y-4 p-5">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Tipo de empleador</p>
        <div className="grid gap-3 sm:grid-cols-2">
          {(['Empresa', 'PersonaNatural'] as EmployerType[]).map((type) => (
            <button
              key={type}
              type="button"
              onClick={() => set('type', type)}
              className={cn(
                'rounded-2xl border p-4 text-left transition',
                values.type === type
                  ? 'border-primary bg-primary-soft/50 ring-2 ring-primary/20'
                  : 'border-line bg-surface hover:border-primary/40',
              )}
            >
              <p className="text-sm font-semibold text-ink">{employerTypeLabel[type]}</p>
              <p className="mt-1 text-xs text-muted">
                {type === 'Empresa'
                  ? 'Publico ofertas en nombre de una organización.'
                  : 'Busco apoyo para tareas puntuales o fijas.'}
              </p>
            </button>
          ))}
        </div>
      </Card>

      <Card className="space-y-4 p-5">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Datos de acceso</p>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Correo electrónico" htmlFor="email">
            <Input
              id="email"
              type="email"
              required
              value={values.email}
              onChange={(event) => set('email', event.target.value)}
            />
          </Field>
          <Field label="Teléfono" htmlFor="phone" hint="Formato chileno: +56 9 1234 5678">
            <Input
              id="phone"
              required
              value={values.phone}
              onChange={(event) => set('phone', event.target.value)}
            />
          </Field>
        </div>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Contraseña" htmlFor="password">
            <div className="relative">
              <Input
                id="password"
                type={showPassword ? 'text' : 'password'}
                required
                minLength={8}
                value={values.password}
                onChange={(event) => set('password', event.target.value)}
                className="pr-11"
              />
              <button
                type="button"
                onClick={() => setShowPassword((value) => !value)}
                className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full p-1.5 text-muted hover:text-ink"
                aria-label="Mostrar contraseña"
              >
                {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
              </button>
            </div>
          </Field>
          <Field label="Confirmar contraseña" htmlFor="confirm">
            <Input
              id="confirm"
              type={showPassword ? 'text' : 'password'}
              required
              value={values.confirm}
              onChange={(event) => set('confirm', event.target.value)}
            />
          </Field>
        </div>
      </Card>

      <Card className="space-y-4 p-5">
        <p className="text-xs font-bold uppercase tracking-[0.16em] text-primary">Identificación</p>
        <Field label="RUT" htmlFor="rut" hint="Persona natural o empresa, con dígito verificador.">
          <Input
            id="rut"
            required
            placeholder="12.345.678-5"
            value={values.rut}
            onChange={(event) => set('rut', formatRut(event.target.value))}
          />
        </Field>
        <RegionCommuneFields
          communes={communes.data}
          communeId={values.communeId}
          onCommuneChange={(communeId) => set('communeId', communeId)}
        />

        {values.type === 'Empresa' ? (
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Nombre de fantasía" htmlFor="businessName">
              <Input
                id="businessName"
                required
                value={values.businessName}
                onChange={(event) => set('businessName', event.target.value)}
              />
            </Field>
            <Field label="Razón social" htmlFor="legalName" hint="Opcional.">
              <Input
                id="legalName"
                value={values.legalName}
                onChange={(event) => set('legalName', event.target.value)}
              />
            </Field>
          </div>
        ) : (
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
        )}
      </Card>

      <div className="space-y-3">
        <Checkbox
          checked={values.adultDeclaration}
          onChange={(event) => set('adultDeclaration', event.target.checked)}
          label="Declaro que soy mayor de edad"
        />
        <Checkbox
          checked={values.acceptTerms}
          onChange={(event) => set('acceptTerms', event.target.checked)}
          label="Acepto los términos de uso y la política de privacidad"
        />
      </div>

      <Button type="submit" size="lg" className="w-full" loading={mutation.isPending}>
        Crear cuenta de empleador <ArrowRight className="h-4 w-4" />
      </Button>
    </form>
  )
}
