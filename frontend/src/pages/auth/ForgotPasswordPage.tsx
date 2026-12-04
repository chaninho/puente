import { useMutation } from '@tanstack/react-query'
import { ArrowLeft, Eye, EyeOff, Mail, RefreshCw } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { toast } from 'sonner'
import { Button, Field, Input } from '@/components/ui'
import { DemoCodeModal } from '@/components/DemoCodeModal'
import { api, getApiError } from '@/lib/api'
import { rememberDemoPassword } from '@/lib/demoAccounts'
import { AuthLayout } from './AuthLayout'

const RESEND_COOLDOWN_SECONDS = 60

interface ForgotPasswordResponse {
  demoCode?: string | null
}

export function ForgotPasswordPage() {
  const navigate = useNavigate()

  const [step, setStep] = useState<'email' | 'code'>('email')
  const [email, setEmail] = useState('')
  const [code, setCode] = useState('')
  const [password, setPassword] = useState('')
  const [confirm, setConfirm] = useState('')
  const [show, setShow] = useState(false)
  const [resendAt, setResendAt] = useState(0)
  const [now, setNow] = useState(() => Date.now())
  const [demoCode, setDemoCode] = useState<string | null>(null)
  const [demoOpen, setDemoOpen] = useState(false)

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])

  const resendInSeconds = Math.max(0, Math.ceil((resendAt - now) / 1000))

  const requestCode = useMutation({
    mutationFn: async (target: string) => {
      const { data } = await api.post<ForgotPasswordResponse>('/auth/forgot-password', {
        email: target,
      })
      return data
    },
    onSuccess: (data, target) => {
      setEmail(target)
      setStep('code')
      setCode('')
      setPassword('')
      setConfirm('')
      setResendAt(Date.now() + RESEND_COOLDOWN_SECONDS * 1000)
      setNow(Date.now())
      setDemoCode(data.demoCode ?? null)
      setDemoOpen(Boolean(data.demoCode))
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const resend = useMutation({
    mutationFn: async () => {
      const { data } = await api.post<ForgotPasswordResponse>('/auth/forgot-password', { email })
      return data
    },
    onSuccess: (data) => {
      setResendAt(Date.now() + RESEND_COOLDOWN_SECONDS * 1000)
      setNow(Date.now())
      setDemoCode(data.demoCode ?? null)
      setDemoOpen(Boolean(data.demoCode))
      toast.success('Si el correo está registrado, enviamos un nuevo código.')
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const reset = useMutation({
    mutationFn: async () =>
      api.post('/auth/reset-password', { email, code, newPassword: password }),
    onSuccess: () => {
      rememberDemoPassword(email, password)
      toast.success('Contraseña actualizada. Ya puedes iniciar sesión.')
      navigate('/login', { replace: true })
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  return (
    <>
      <AuthLayout
        title={step === 'email' ? 'Recupera tu acceso' : 'Revisa tu correo'}
        subtitle={
          step === 'email'
            ? 'Te enviaremos un código de 6 dígitos para restablecer tu contraseña.'
            : `Si ${email} está registrado, recibirás un código de 6 dígitos.`
        }
        footer={
          <Link to="/login" className="inline-flex items-center gap-2 font-semibold text-primary hover:underline">
            <ArrowLeft className="h-4 w-4" /> Volver a iniciar sesión
          </Link>
        }
      >
        {step === 'email' ? (
          <form
            onSubmit={(event) => {
              event.preventDefault()
              requestCode.mutate(email.trim().toLowerCase())
            }}
            className="space-y-4"
          >
            <Field label="Correo electrónico" htmlFor="email">
              <div className="relative">
                <Mail className="pointer-events-none absolute left-4 top-1/2 h-4 w-4 -translate-y-1/2 text-muted" />
                <Input
                  id="email"
                  type="email"
                  required
                  autoComplete="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  placeholder="tu@correo.cl"
                  className="pl-11"
                />
              </div>
            </Field>
            <Button type="submit" size="lg" className="w-full" loading={requestCode.isPending}>
              Enviar código
            </Button>
          </form>
        ) : (
          <form
            onSubmit={(event) => {
              event.preventDefault()

              if (code.length !== 6) {
                toast.error('Ingresa el código de 6 dígitos.')
                return
              }

              if (password !== confirm) {
                toast.error('Las contraseñas no coinciden.')
                return
              }

              reset.mutate()
            }}
            className="space-y-4"
          >
            <Field
              label="Código de recuperación"
              htmlFor="code"
              hint="Ingresa los 6 dígitos del correo. En esta demo puedes verlos en el aviso de demostración."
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

            <Field
              label="Nueva contraseña"
              htmlFor="password"
              hint="Al menos 8 caracteres, con mayúscula, minúscula, número y símbolo."
            >
              <div className="relative">
                <Input
                  id="password"
                  type={show ? 'text' : 'password'}
                  required
                  minLength={8}
                  autoComplete="new-password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  className="pr-11"
                />
                <button
                  type="button"
                  onClick={() => setShow((value) => !value)}
                  className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full p-1.5 text-muted hover:text-ink"
                  aria-label={show ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                >
                  {show ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              </div>
            </Field>

            <Field label="Confirmar contraseña" htmlFor="confirm">
              <Input
                id="confirm"
                type={show ? 'text' : 'password'}
                required
                minLength={8}
                autoComplete="new-password"
                value={confirm}
                onChange={(event) => setConfirm(event.target.value)}
              />
            </Field>

            <Button
              type="submit"
              size="lg"
              className="w-full"
              loading={reset.isPending}
              disabled={code.length !== 6}
            >
              Cambiar contraseña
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
                {resendInSeconds > 0 ? `Reenviar en ${resendInSeconds} s` : 'Reenviar código'}
              </Button>
              {demoCode && (
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  onClick={() => setDemoOpen(true)}
                >
                  Ver código de demostración
                </Button>
              )}
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => {
                  setStep('email')
                  setCode('')
                  setPassword('')
                  setConfirm('')
                  setDemoCode(null)
                  setDemoOpen(false)
                }}
              >
                Usar otro correo
              </Button>
            </div>
          </form>
        )}
      </AuthLayout>

      <DemoCodeModal
        open={demoOpen}
        onOpenChange={setDemoOpen}
        code={demoCode}
        onUseCode={(value) => {
          setCode(value)
          setDemoOpen(false)
        }}
      />
    </>
  )
}
