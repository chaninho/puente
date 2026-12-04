import { useQuery } from '@tanstack/react-query'
import {
  ArrowRight,
  BadgeCheck,
  BriefcaseBusiness,
  Clock3,
  GraduationCap,
  Handshake,
  MapPin,
  Search,
  ShieldCheck,
  Sparkles,
  Star,
  UsersRound,
} from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Logo } from '@/components/Logo'
import { Badge, Button, Card, RatingStars, Spinner } from '@/components/ui'
import { useAuth } from '@/context/AuthContext'
import { api } from '@/lib/api'
import { money, offerTypeLabel, relative } from '@/lib/format'
import type { OfferListItem, PagedResult } from '@/lib/types'

export function LandingPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [query, setQuery] = useState('')

  const { data, isLoading } = useQuery({
    queryKey: ['landing-offers'],
    queryFn: async () =>
      (await api.get<PagedResult<OfferListItem>>('/offers', { params: { pageSize: 3, onlyOpen: true } }))
        .data,
  })

  const submit = (event: React.FormEvent) => {
    event.preventDefault()
    navigate(query ? `/ofertas?query=${encodeURIComponent(query)}` : '/ofertas')
  }

  return (
    <div className="min-h-screen overflow-x-hidden bg-paper">
      <div className="page-grid">
        <header className="mx-auto flex w-full max-w-7xl items-center justify-between px-5 py-5 sm:px-8">
          <Logo />
          <nav className="hidden items-center gap-7 text-sm font-semibold text-ink-soft md:flex">
            <a href="#como-funciona" className="transition hover:text-primary">
              Cómo funciona
            </a>
            <a href="#oportunidades" className="transition hover:text-primary">
              Oportunidades
            </a>
            <a href="#confianza" className="transition hover:text-primary">
              Confianza
            </a>
          </nav>
          <div className="flex items-center gap-2">
            {user ? (
              <Button onClick={() => navigate('/app')}>
                Ir a mi panel <ArrowRight className="h-4 w-4" />
              </Button>
            ) : (
              <>
                <Link
                  to="/login"
                  className="hidden rounded-full px-4 py-2.5 text-sm font-semibold text-ink-soft transition hover:bg-paper-2 sm:block"
                >
                  Iniciar sesión
                </Link>
                <Button onClick={() => navigate('/registro')}>Crear cuenta</Button>
              </>
            )}
          </div>
        </header>

        <section className="mx-auto grid w-full max-w-7xl items-center gap-12 px-5 pb-16 pt-10 sm:px-8 lg:grid-cols-[1.05fr_0.95fr] lg:pb-24 lg:pt-16">
          <div className="relative">

            <h1 className="font-display text-[clamp(2.75rem,6vw,4.9rem)] font-semibold leading-[0.98] tracking-[-0.035em] text-ink">
              Tu talento,
              <br />
              <span className="relative inline-block text-primary">
                tu horario
                <svg
                  viewBox="0 0 300 18"
                  preserveAspectRatio="none"
                  className="absolute -bottom-2 left-0 h-3 w-full text-accent"
                  aria-hidden
                >
                  <path d="M2 13C65 4 160 3 298 9" stroke="currentColor" strokeWidth="7" strokeLinecap="round" fill="none" />
                </svg>
              </span>
              <br />
              tu oportunidad.
            </h1>
            <p className="mt-7 max-w-xl text-base leading-relaxed text-muted sm:text-lg">
              Puente conecta estudiantes de educación superior con empleadores que buscan talento
              para trabajos puntuales o fijos. Sin intermediarios innecesarios: postula, conecta y
              califica.
            </p>

            <form onSubmit={submit} className="mt-8 flex max-w-xl flex-col gap-2 rounded-3xl border border-line bg-surface p-2 shadow-card sm:flex-row">
              <div className="flex flex-1 items-center gap-2 px-3">
                <Search className="h-5 w-5 shrink-0 text-muted" />
                <input
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                  placeholder="Ej: garzón, diseñador, profesor particular…"
                  className="h-11 w-full bg-transparent text-sm text-ink outline-none placeholder:text-muted/70"
                />
              </div>
              <Button type="submit" size="lg" className="shrink-0">
                Buscar oportunidades
              </Button>
            </form>

            <div className="mt-8 flex flex-wrap items-center gap-x-8 gap-y-3 text-sm text-muted">
              <span className="inline-flex items-center gap-2">
                <ShieldCheck className="h-4 w-4 text-primary" /> Validación de identidad
              </span>
              <span className="inline-flex items-center gap-2">
                <Clock3 className="h-4 w-4 text-primary" /> Disponibilidad real
              </span>
              <span className="inline-flex items-center gap-2">
                <Star className="h-4 w-4 text-accent" /> Reputación transparente
              </span>
            </div>
          </div>

          <div className="relative">
            <div className="absolute -left-6 top-8 h-24 w-24 rounded-full bg-accent/40 blur-2xl" />
            <div className="absolute -right-4 bottom-0 h-32 w-32 rounded-full bg-primary/20 blur-2xl" />
            <Card className="relative rotate-[1.5deg] rounded-[2rem] border-line/70 p-5 shadow-float">
              <div className="flex items-center justify-between">
                <Badge tone="primary">
                  <Sparkles className="h-3.5 w-3.5" /> Oferta destacada
                </Badge>
                <span className="text-xs text-muted">Hace 2 h</span>
              </div>
              <h3 className="mt-4 font-display text-2xl font-semibold text-ink">
                Garzón/a para evento de fin de semana
              </h3>
              <div className="mt-2 flex flex-wrap items-center gap-3 text-sm text-muted">
                <span className="inline-flex items-center gap-1">
                  <MapPin className="h-4 w-4" /> Concepción
                </span>
                <span className="inline-flex items-center gap-1">
                  <Clock3 className="h-4 w-4" /> Sábado · 18:00–23:00
                </span>
              </div>
              <div className="mt-5 flex items-end justify-between rounded-2xl bg-paper p-4">
                <div>
                  <p className="text-xs font-semibold uppercase tracking-wide text-muted">Pago</p>
                  <p className="mt-1 font-display text-2xl font-bold text-ink">
                    $32.000 <span className="text-sm font-medium text-muted">total</span>
                  </p>
                </div>
                <Badge tone="success">Puntual</Badge>
              </div>
              <div className="mt-4 flex items-center justify-between border-t border-line pt-4">
                <div className="flex items-center gap-2">
                  <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-ink text-xs font-bold text-white">
                    CB
                  </div>
                  <div>
                    <p className="text-xs font-semibold text-ink">Café Biobío</p>
                    <div className="flex items-center gap-1">
                      <Star className="h-3 w-3 fill-accent text-accent" />
                      <span className="text-[11px] text-muted">4.8 · 12 calificaciones</span>
                    </div>
                  </div>
                </div>
                <span className="rounded-full bg-primary-soft px-3 py-1.5 text-xs font-semibold text-primary-dark">
                  6 postulantes
                </span>
              </div>
            </Card>
            <Card className="absolute -bottom-8 -left-4 w-[220px] rotate-[-3deg] rounded-2xl p-4 shadow-float sm:-left-10">
              <div className="flex items-center gap-2">
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-success-soft text-success">
                  <Handshake className="h-4 w-4" />
                </span>
                <div>
                  <p className="text-xs font-semibold text-ink">Conexión aceptada</p>
                  <p className="text-[11px] text-muted">Datos de contacto desbloqueados</p>
                </div>
              </div>
            </Card>
          </div>
        </section>

        <section className="border-y border-line bg-surface/70">
          <div className="mx-auto grid w-full max-w-7xl grid-cols-3 divide-line px-5 py-8 sm:divide-x sm:px-8">
            {[
              ['1.000+', 'ofertas activas'],
              ['7 días', 'para responder'],
              ['1 etiqueta', 'por evaluador'],
            ].map(([value, label]) => (
              <div key={label} className="px-4 py-2 text-center">
                <p className="font-display text-2xl font-bold text-ink sm:text-3xl">{value}</p>
                <p className="mt-1 text-xs font-medium text-muted sm:text-sm">{label}</p>
              </div>
            ))}
          </div>
        </section>

        <section id="como-funciona" className="mx-auto w-full max-w-7xl px-5 py-20 sm:px-8">
          <div className="mx-auto max-w-2xl text-center">
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-primary">Simple y directo</p>
            <h2 className="mt-3 font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
              Un puente en tres pasos
            </h2>
            <p className="mt-3 text-muted">
              Diseñado para que estudiar y trabajar no compitan entre sí.
            </p>
          </div>
          <div className="mt-12 grid gap-5 md:grid-cols-3">
            {[
              {
                icon: <GraduationCap className="h-6 w-6" />,
                title: 'Crea tu perfil',
                text: 'Valida tu correo institucional, declara tu disponibilidad y sube tu certificado de alumno regular.',
                tone: 'bg-primary-soft text-primary-dark',
              },
              {
                icon: <Search className="h-6 w-6" />,
                title: 'Encuentra o publica',
                text: 'Los estudiantes postulan a ofertas compatibles. Los empleadores también pueden invitar directamente.',
                tone: 'bg-accent-soft text-[#8a5c07]',
              },
              {
                icon: <Handshake className="h-6 w-6" />,
                title: 'Conecta y califica',
                text: 'Al aceptar una propuesta se desbloquean los datos de contacto. Después, ambas partes se evalúan.',
                tone: 'bg-success-soft text-success',
              },
            ].map((step, index) => (
              <Card key={step.title} className="relative overflow-hidden p-7">
                <span className="absolute right-5 top-5 font-display text-5xl font-bold text-line/80">
                  0{index + 1}
                </span>
                <span className={`flex h-12 w-12 items-center justify-center rounded-2xl ${step.tone}`}>
                  {step.icon}
                </span>
                <h3 className="mt-5 font-display text-xl font-semibold text-ink">{step.title}</h3>
                <p className="mt-2 text-sm leading-relaxed text-muted">{step.text}</p>
              </Card>
            ))}
          </div>
        </section>

        <section id="oportunidades" className="bg-ink py-20 text-white">
          <div className="mx-auto w-full max-w-7xl px-5 sm:px-8">
            <div className="flex flex-wrap items-end justify-between gap-4">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.2em] text-accent">Recién publicadas</p>
                <h2 className="mt-3 font-display text-3xl font-semibold tracking-tight sm:text-4xl">
                  Oportunidades que están pasando ahora
                </h2>
              </div>
              <Link
                to="/ofertas"
                className="inline-flex items-center gap-2 rounded-full border border-white/20 px-5 py-2.5 text-sm font-semibold text-white transition hover:bg-white/10"
              >
                Ver todas <ArrowRight className="h-4 w-4" />
              </Link>
            </div>

            <div className="mt-10 grid gap-4 md:grid-cols-3">
              {isLoading && (
                <div className="col-span-full flex justify-center py-10">
                  <Spinner className="h-7 w-7 text-white" />
                </div>
              )}
              {data?.items.map((offer) => (
                <Link
                  key={offer.id}
                  to={`/ofertas/${offer.id}`}
                  className="group rounded-3xl border border-white/10 bg-white/[0.06] p-6 transition hover:-translate-y-1 hover:border-accent/50 hover:bg-white/[0.09]"
                >
                  <div className="flex items-center justify-between">
                    <span className="rounded-full bg-white/10 px-3 py-1 text-xs font-semibold text-white/80">
                      {offerTypeLabel[offer.type]}
                    </span>
                    <span className="text-xs text-white/50">{relative(offer.createdAt)}</span>
                  </div>
                  <h3 className="mt-4 line-clamp-2 font-display text-xl font-semibold leading-snug">
                    {offer.title}
                  </h3>
                  <div className="mt-3 flex flex-wrap gap-3 text-xs text-white/60">
                    <span className="inline-flex items-center gap-1">
                      <MapPin className="h-3.5 w-3.5" /> {offer.commune.name}
                    </span>
                    <span className="inline-flex items-center gap-1">
                      <BriefcaseBusiness className="h-3.5 w-3.5" />{' '}
                      {offer.categories[0]?.name ?? 'Sin habilidades'}
                    </span>
                  </div>
                  <div className="mt-5 flex items-center justify-between border-t border-white/10 pt-4">
                    <p className="font-display text-xl font-bold text-accent">
                      {money(offer.amount, offer.paymentUnit)}
                    </p>
                    <span className="inline-flex items-center gap-1 text-xs text-white/60">
                      <UsersRound className="h-3.5 w-3.5" /> {offer.applicationCount}
                    </span>
                  </div>
                </Link>
              ))}
              {!isLoading && !data?.items.length && (
                <p className="col-span-full text-sm text-white/60">
                  Aún no hay ofertas publicadas. ¡Sé el primero en crear una!
                </p>
              )}
            </div>
          </div>
        </section>

        <section id="confianza" className="mx-auto grid w-full max-w-7xl gap-10 px-5 py-20 sm:px-8 lg:grid-cols-2 lg:items-center">
          <div>
            <p className="text-xs font-bold uppercase tracking-[0.2em] text-primary">Confianza primero</p>
            <h2 className="mt-3 font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
              Un sistema pensado para cuidar a ambas partes
            </h2>
            <p className="mt-4 max-w-xl text-muted">
              Cada interacción cuenta. Puente valida identidades, protege los datos privados y
              mantiene un historial transparente de reputación.
            </p>
            <div className="mt-8 grid gap-4 sm:grid-cols-2">
              {[
                {
                  icon: <BadgeCheck className="h-5 w-5" />,
                  title: 'Correo institucional',
                  text: 'Solo estudiantes de instituciones acreditadas pueden registrarse.',
                },
                {
                  icon: <ShieldCheck className="h-5 w-5" />,
                  title: 'Datos privados',
                  text: 'El contacto se revela únicamente cuando la propuesta es aceptada.',
                },
                {
                  icon: <Star className="h-5 w-5" />,
                  title: 'Reputación real',
                  text: 'Etiquetas y puntajes de conexiones efectivamente concretadas.',
                },
                {
                  icon: <Clock3 className="h-5 w-5" />,
                  title: 'Plazos claros',
                  text: 'Respuestas y calificaciones con ventanas visibles para todos.',
                },
              ].map((item) => (
                <div key={item.title} className="rounded-2xl border border-line bg-surface p-4">
                  <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-primary-soft text-primary">
                    {item.icon}
                  </span>
                  <p className="mt-3 text-sm font-semibold text-ink">{item.title}</p>
                  <p className="mt-1 text-xs leading-relaxed text-muted">{item.text}</p>
                </div>
              ))}
            </div>
          </div>

          <Card className="overflow-hidden p-0">
            <div className="bg-primary px-7 py-6 text-white">
              <p className="text-sm font-semibold text-white/70">Reputación de Camila R.</p>
              <div className="mt-2 flex items-center gap-3">
                <span className="font-display text-5xl font-bold">4.9</span>
                <div>
                  <div className="flex gap-0.5 text-accent">
                    {Array.from({ length: 5 }).map((_, index) => (
                      <Star key={index} className="h-4 w-4 fill-current" />
                    ))}
                  </div>
                  <p className="mt-1 text-xs text-white/70">18 evaluaciones de empleadores</p>
                </div>
              </div>
            </div>
            <div className="space-y-3 p-6">
              {[
                ['Puntual', '24'],
                ['Buena comunicación', '19'],
                ['Proactiva', '14'],
                ['Responsable', '12'],
              ].map(([label, count]) => (
                <div key={label} className="flex items-center justify-between rounded-xl bg-paper px-4 py-3">
                  <span className="text-sm font-medium text-ink">{label}</span>
                  <span className="text-xs font-semibold text-muted">{count} veces</span>
                </div>
              ))}
              <div className="flex items-center justify-between pt-2">
                <span className="text-xs text-muted">Perfil verificado</span>
                <RatingStars value={4.9} />
              </div>
            </div>
          </Card>
        </section>

        <section className="mx-auto w-full max-w-7xl px-5 pb-20 sm:px-8">
          <div className="relative overflow-hidden rounded-[2.5rem] bg-primary px-6 py-14 text-center text-white sm:px-12">
            <div className="absolute -left-16 -top-16 h-56 w-56 rounded-full bg-white/10" />
            <div className="absolute -bottom-20 -right-10 h-64 w-64 rounded-full bg-accent/20" />
            <h2 className="relative font-display text-3xl font-semibold tracking-tight sm:text-4xl">
              ¿Listo para cruzar el puente?
            </h2>
            <p className="relative mx-auto mt-3 max-w-xl text-white/80">
              Crea tu cuenta gratuita en menos de dos minutos. Estudiantes con correo institucional y
              empleadores con RUT validado.
            </p>
            <div className="relative mt-8 flex flex-wrap justify-center gap-3">
              <Button
                variant="accent"
                size="lg"
                onClick={() => navigate('/registro?tipo=estudiante')}
              >
                Soy estudiante <ArrowRight className="h-4 w-4" />
              </Button>
              <Button
                variant="outline"
                size="lg"
                className="border-white/30 bg-transparent text-white hover:border-white/60 hover:bg-white/10"
                onClick={() => navigate('/registro?tipo=empleador')}
              >
                Soy empleador
              </Button>
            </div>
          </div>
        </section>

        <footer className="border-t border-line bg-surface">
          <div className="mx-auto flex w-full max-w-7xl flex-col items-center justify-between gap-4 px-5 py-8 sm:flex-row sm:px-8">
            <Logo />
            <p className="text-xs text-muted">
              © {new Date().getFullYear()} Puente · Proyecto de integración INACAP · Chile
            </p>
            <div className="flex gap-4 text-xs font-semibold text-muted">
              <Link to="/ofertas" className="hover:text-primary">
                Ofertas
              </Link>
              <Link to="/login" className="hover:text-primary">
                Ingresar
              </Link>
              <Link to="/registro" className="hover:text-primary">
                Registrarme
              </Link>
            </div>
          </div>
        </footer>
      </div>
    </div>
  )
}
