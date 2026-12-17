import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { ArrowRight, Eye, EyeOff, LockKeyhole, Mail, RotateCcw } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { toast } from 'sonner'
import { z } from 'zod'
import { Button, Field, Input } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { api, getApiError } from '@/lib/api'
import {
  DEMO_ACCOUNTS,
  DEMO_MODE,
  forgetDemoPasswords,
  getDemoPassword,
} from '@/lib/demoAccounts'
import { AuthLayout } from './AuthLayout'

const schema = z.object({
  email: z.string().email('Ingresa un correo válido.'),
  password: z.string().min(1, 'Ingresa tu contraseña.'),
})

type FormValues = z.infer<typeof schema>

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [showPassword, setShowPassword] = useState(false)

  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '' },
  })

  const mutation = useMutation({
    mutationFn: (values: FormValues) => login(values.email, values.password),
    onSuccess: () => {
      const from = (location.state as { from?: string } | null)?.from
      navigate(from && from !== '/login' ? from : '/app', { replace: true })
    },
    onError: (err, values) => {
      const apiError = getApiError(err)
      const needsVerification = apiError.code === 'email_not_verified'

      toast.error(apiError.message, {
        action: needsVerification
          ? {
              label: 'Verificar correo',
              onClick: () =>
                navigate(`/verificar?email=${encodeURIComponent(values.email)}`),
            }
          : undefined,
      })
    },
  })

  const restoreDemo = useMutation({
    mutationFn: async () => api.post('/auth/demo/restore'),
    onSuccess: () => {
      forgetDemoPasswords()
      toast.success('Cuentas y conexiones demo restauradas. Usa las claves originales.')
    },
    onError: (err) => {
      toast.error(getApiError(err).message)
    },
  })

  const quickLogin = (email: string, password: string) => {
    setValue('email', email)
    setValue('password', password)
    mutation.mutate({ email, password })
  }

  return (
    <AuthLayout
      wide
      title="Bienvenido de vuelta"
      subtitle="Ingresa para revisar tus ofertas, propuestas y conexiones."
    >
      <div className="mx-auto w-full max-w-md">
        <form onSubmit={handleSubmit((values) => mutation.mutate(values))} className="space-y-4">
        <Field label="Correo electrónico" error={errors.email?.message} htmlFor="email">
          <div className="relative">
            <Mail className="pointer-events-none absolute left-4 top-1/2 h-4 w-4 -translate-y-1/2 text-muted" />
            <Input
              id="email"
              type="email"
              autoComplete="email"
              placeholder="tu@correo.cl"
              className="pl-11"
              {...register('email')}
            />
          </div>
        </Field>

        <Field label="Contraseña" error={errors.password?.message} htmlFor="password">
          <div className="relative">
            <LockKeyhole className="pointer-events-none absolute left-4 top-1/2 h-4 w-4 -translate-y-1/2 text-muted" />
            <Input
              id="password"
              type={showPassword ? 'text' : 'password'}
              autoComplete="current-password"
              placeholder="••••••••"
              className="pl-11 pr-11"
              {...register('password')}
            />
            <button
              type="button"
              onClick={() => setShowPassword((value) => !value)}
              className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full p-1.5 text-muted hover:text-ink"
              aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
            >
              {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
            </button>
          </div>
        </Field>

        <div className="flex justify-end">
          <Link to="/recuperar" className="text-sm font-semibold text-primary hover:underline">
            ¿Olvidaste tu contraseña?
          </Link>
        </div>

        <Button type="submit" size="lg" className="w-full" loading={mutation.isPending}>
          Ingresar <ArrowRight className="h-4 w-4" />
        </Button>
        </form>

        <div className="mt-6 text-center text-sm text-muted">
          ¿Aún no tienes cuenta?{' '}
          <Link to="/registro" className="font-semibold text-primary hover:underline">
            Crear una cuenta
          </Link>
        </div>
      </div>

      {DEMO_MODE && (
        <div className="mt-8 rounded-2xl border border-dashed border-line bg-paper/70 p-4">
          <p className="text-xs font-bold uppercase tracking-wider text-muted">Cuentas de prueba</p>
          <div className="mt-3 flex flex-nowrap gap-2 overflow-x-auto pb-2">
            {DEMO_ACCOUNTS.map((account) => {
              const password = getDemoPassword(account.email, account.password)
              const passwordUpdated = password !== account.password

              return (
                <button
                  key={account.email}
                  type="button"
                  onClick={() => quickLogin(account.email, password)}
                  className="min-w-[7.5rem] flex-1 rounded-xl border border-line bg-surface px-3 py-2 text-left text-xs font-semibold text-ink-soft transition hover:border-primary/40 hover:text-primary"
                >
                  {account.label}
                  <span className="mt-0.5 block truncate text-[10px] font-normal text-muted">
                    {account.email}
                  </span>
                  {passwordUpdated && (
                    <span className="mt-1 block text-[10px] font-semibold text-primary">
                      Clave actualizada
                    </span>
                  )}
                </button>
              )
            })}
          </div>
          <div className="mt-3 flex justify-end">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              loading={restoreDemo.isPending}
              onClick={() => restoreDemo.mutate()}
            >
              <RotateCcw className="h-4 w-4" /> Restaurar cuentas demo
            </Button>
          </div>
        </div>
      )}
    </AuthLayout>
  )
}
