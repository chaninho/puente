import { Compass, Home } from 'lucide-react'
import { Link, useNavigate } from 'react-router-dom'
import { Button, Card } from '@/components/ui'
import { Logo } from '@/components/Logo'

export function NotFoundPage() {
  const navigate = useNavigate()

  return (
    <div className="flex min-h-screen items-center justify-center bg-paper px-5 py-12">
      <Card className="w-full max-w-lg p-8 text-center sm:p-10">
        <div className="mb-6 flex justify-center">
          <Logo />
        </div>
        <p className="font-display text-6xl font-bold text-primary">404</p>
        <h1 className="mt-3 font-display text-2xl font-semibold text-ink">
          No encontramos esta página
        </h1>
        <p className="mt-2 text-sm text-muted">
          El enlace puede estar roto o la página pudo haberse movido. Vuelve al inicio o explora las
          oportunidades disponibles.
        </p>
        <div className="mt-7 flex flex-col justify-center gap-2 sm:flex-row">
          <Button onClick={() => navigate('/')}>
            <Home className="h-4 w-4" /> Ir al inicio
          </Button>
          <Button variant="outline" onClick={() => navigate('/ofertas')}>
            <Compass className="h-4 w-4" /> Ver ofertas
          </Button>
        </div>
        <p className="mt-6 text-xs text-muted">
          ¿Necesitas ayuda?{' '}
          <Link to="/login" className="font-semibold text-primary hover:underline">
            Inicia sesión
          </Link>
        </p>
      </Card>
    </div>
  )
}
