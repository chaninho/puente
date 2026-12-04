import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowLeft, BadgeCheck, Handshake, ShieldCheck, Star } from 'lucide-react'
import { Logo } from '@/components/Logo'

export function AuthLayout({
  title,
  subtitle,
  children,
  footer,
  wide = false,
}: {
  title: string
  subtitle?: string
  children: ReactNode
  footer?: ReactNode
  wide?: boolean
}) {
  return (
    <div className="grid min-h-screen bg-paper lg:grid-cols-[0.9fr_1.1fr]">
      <aside className="relative hidden overflow-hidden bg-ink p-10 text-white lg:flex lg:flex-col lg:justify-between">
        <div className="absolute -right-24 top-1/4 h-80 w-80 rounded-full bg-primary/30 blur-3xl" />
        <div className="absolute -bottom-20 -left-20 h-72 w-72 rounded-full bg-accent/20 blur-3xl" />
        <Logo light />
        <div className="relative max-w-md">
          <p className="text-xs font-bold uppercase tracking-[0.22em] text-accent">
            Talento estudiantil
          </p>
          <h2 className="mt-4 font-display text-4xl font-semibold leading-[1.05] tracking-tight">
            El puente entre lo que sabes hacer y lo que necesitan.
          </h2>
          <p className="mt-5 text-sm leading-relaxed text-white/65">
            Perfiles verificados, disponibilidad real y reputación construida en cada conexión.
          </p>
          <div className="mt-8 space-y-3">
            {[
              [<ShieldCheck className="h-4 w-4" key="s" />, 'Correo institucional validado'],
              [<BadgeCheck className="h-4 w-4" key="b" />, 'Datos de contacto protegidos'],
              [<Star className="h-4 w-4" key="r" />, 'Evaluaciones de ambas partes'],
              [<Handshake className="h-4 w-4" key="h" />, 'Conexiones con plazos claros'],
            ].map(([icon, label]) => (
              <div key={String(label)} className="flex items-center gap-3 text-sm text-white/80">
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-white/10 text-accent">
                  {icon}
                </span>
                {label}
              </div>
            ))}
          </div>
        </div>
        <p className="relative text-xs text-white/40">
          Puente · Proyecto de integración INACAP · Chile
        </p>
      </aside>

      <main className="flex flex-col">
        <div className="flex items-center justify-between px-5 py-5 sm:px-8 lg:justify-end">
          <div className="lg:hidden">
            <Logo />
          </div>
          <Link
            to="/"
            className="inline-flex items-center gap-2 rounded-full px-3 py-2 text-sm font-semibold text-muted transition hover:bg-paper-2 hover:text-ink"
          >
            <ArrowLeft className="h-4 w-4" /> Volver al inicio
          </Link>
        </div>
        <div className="flex flex-1 items-center justify-center px-5 pb-12 sm:px-8">
          <div className={wide ? 'w-full max-w-2xl' : 'w-full max-w-md'}>
            <h1 className="font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
              {title}
            </h1>
            {subtitle && <p className="mt-2 text-sm text-muted">{subtitle}</p>}
            <div className="mt-8">{children}</div>
            {footer && <div className="mt-6 text-center text-sm text-muted">{footer}</div>}
          </div>
        </div>
      </main>
    </div>
  )
}
