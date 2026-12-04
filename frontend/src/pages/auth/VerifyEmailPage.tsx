import { useMutation } from '@tanstack/react-query'
import { ArrowLeft, MailCheck, RefreshCw, ShieldCheck } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { toast } from 'sonner'
import { Alert, Button, Field, Input } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import { AuthLayout } from './AuthLayout'

const FALLBACK_LIFETIME_MS = 10 * 60 * 1000
const FALLBACK_COOLDOWN_SECONDS = 60

function formatRemaining(totalSeconds: number) {
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${minutes.toString().padStart(2, '0')}:${seconds.toString().padStart(2, '0')}`
}

export function VerifyEmailPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const { verifyEmail } = useAuth()

  const email = params.get('email')?.trim() ?? ''
  const cooldownSeconds = Math.max(
    0,
    Number(params.get('cooldown') ?? FALLBACK_COOLDOWN_SECONDS) || FALLBACK_COOLDOWN_SECONDS,
  )

  const [initialExpiresAt] = useState(() => {
    const fromQuery = Number(params.get('expira') ?? 0)
    return Number.isFinite(fromQuery) && fromQuery > Date.now()
      ? fromQuery
      : Date.now() + FALLBACK_LIFETIME_MS
  })

  const [lifetimeMs] = useState(() => Math.max(60_000, initialExpiresAt - Date.now()))
  const [expiresAt, setExpiresAt] = useState(initialExpiresAt)
  const [resendAt, setResendAt] = useState(() => Date.now() + cooldownSeconds * 1000)
  const [now, setNow] = useState(() => Date.now())
  const [code, setCode] = useState('')

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])

  const remainingSeconds = Math.max(0, Math.ceil((expiresAt - now) / 1000))
  const resendInSeconds = Math.max(0, Math.ceil((resendAt - now) / 1000))
  const expired = remainingSeconds <= 0

  const verify = useMutation({
    mutationFn: () => verifyEmail(email, code),
    onSuccess: () => {
      toast.success('Correo verificado. ¡Bienvenido a Puente!')
      navigate('/app', { replace: true })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const resend = useMutation({
    mutationFn: () => api.post('/auth/resend-verification', { email }),
    onSuccess: () => {
      const refreshedAt = Date.now()
      setExpiresAt(refreshedAt + lifetimeMs)
      setResendAt(refreshedAt + cooldownSeconds * 1000)
      setNow(refreshedAt)
      setCode('')
      toast.success('Si el correo está pendiente, enviamos un nuevo código.')
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  return (
    <AuthLayout
      title="Verifica tu correo"
      subtitle={
        email
          ? `Enviamos un código de 6 dígitos a ${email}.`
          : 'Necesitamos tu correo para completar la verificación.'
      }
      footer={
        <Link
          to="/login"
          className="inline-flex items-center gap-2 font-semibold text-primary hover:underline"
        >
          <ArrowLeft className="h-4 w-4" /> Volver a iniciar sesión
        </Link>
      }
    >
      {!email ? (
        <div className="space-y-4">
          <Alert tone="warn">
            Falta el correo a verificar. Vuelve a registrarte o inicia sesión para solicitarlo de
            nuevo.
          </Alert>
          <Button variant="outline" className="w-full" onClick={() => navigate('/registro')}>
            Ir al registro
          </Button>
        </div>
      ) : (
        <form
          onSubmit={(event) => {
            event.preventDefault()
            if (code.length === 6) verify.mutate()
          }}
          className="space-y-5"
        >
          <div className="flex items-center gap-3 rounded-2xl bg-primary-soft/60 px-4 py-3 text-sm text-primary-dark">
            <ShieldCheck className="h-5 w-5 shrink-0" />
            <p>
              {expired
                ? 'El código venció. Solicita uno nuevo para continuar.'
                : `El código vence en ${formatRemaining(remainingSeconds)}.`}
            </p>
          </div>

          <Field
            label="Código de verificación"
            htmlFor="code"
            hint="Ingresa los 6 dígitos del correo. Revisa también la carpeta de spam."
          >
            <Input
              id="code"
              inputMode="numeric"
              autoComplete="one-time-code"
              autoFocus
              placeholder="000000"
              maxLength={6}
              value={code}
              onChange={(event) => {
                setCode(event.target.value.replace(/\D/g, '').slice(0, 6))
              }}
              className="text-center text-2xl font-semibold tracking-[0.45em]"
            />
          </Field>

          <Button
            type="submit"
            size="lg"
            className="w-full"
            loading={verify.isPending}
            disabled={code.length !== 6 || expired}
          >
            <MailCheck className="h-4 w-4" /> Verificar y entrar
          </Button>

          <div className="flex flex-col items-center gap-2 pt-1">
            <p className="text-sm text-muted">¿No recibiste el código?</p>
            <Button
              type="button"
              variant="ghost"
              size="sm"
              loading={resend.isPending}
              disabled={resendInSeconds > 0}
              onClick={() => resend.mutate()}
            >
              <RefreshCw className="h-4 w-4" />
              {resendInSeconds > 0
                ? `Reenviar en ${resendInSeconds} s`
                : 'Reenviar código'}
            </Button>
          </div>

          {import.meta.env.DEV && (
            <Alert tone="info">
              En desarrollo el código aparece en la consola del backend (busca “Correo de
              verificación”).
            </Alert>
          )}
        </form>
      )}
    </AuthLayout>
  )
}
