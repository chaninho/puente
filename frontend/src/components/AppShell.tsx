import { useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'
import * as DropdownMenu from '@radix-ui/react-dropdown-menu'
import {
  BadgeCheck,
  BriefcaseBusiness,
  Building2,
  CalendarClock,
  ChevronDown,
  Compass,
  Flag,
  GraduationCap,
  LayoutDashboard,
  LogOut,
  Menu,
  Settings2,
  SlidersHorizontal,
  UserRound,
  X,
} from 'lucide-react'
import { useAuth } from '@/context/AuthContext'
import { cn } from '@/lib/cn'
import { Logo } from '@/components/Logo'
import { NotificationBell } from '@/components/NotificationBell'
import { Avatar } from '@/components/ui'
import type { Role } from '@/lib/types'

interface NavItem {
  to: string
  label: string
  icon: React.ReactNode
  roles?: Role[]
  end?: boolean
}

const navItems: NavItem[] = [
  { to: '/app', label: 'Inicio', icon: <LayoutDashboard className="h-[18px] w-[18px]" />, end: true },
  {
    to: '/ofertas',
    label: 'Explorar ofertas',
    icon: <Compass className="h-[18px] w-[18px]" />,
    roles: ['Estudiante', 'Administrador'],
  },
  {
    to: '/mis-ofertas',
    label: 'Mis ofertas',
    icon: <BriefcaseBusiness className="h-[18px] w-[18px]" />,
    roles: ['Empleador'],
  },
  {
    to: '/estudiantes',
    label: 'Buscar estudiantes',
    icon: <GraduationCap className="h-[18px] w-[18px]" />,
    roles: ['Empleador'],
  },
  {
    to: '/postulaciones',
    label: 'Mis postulaciones',
    icon: <BadgeCheck className="h-[18px] w-[18px]" />,
    roles: ['Estudiante'],
  },
  {
    to: '/conexiones',
    label: 'Conexiones',
    icon: <CalendarClock className="h-[18px] w-[18px]" />,
    roles: ['Estudiante', 'Empleador'],
  },
  {
    to: '/admin',
    label: 'Resumen',
    icon: <Settings2 className="h-[18px] w-[18px]" />,
    roles: ['Administrador'],
    end: true,
  },
  {
    to: '/admin/catalogos',
    label: 'Catálogos',
    icon: <Building2 className="h-[18px] w-[18px]" />,
    roles: ['Administrador'],
  },
  {
    to: '/admin/umbrales',
    label: 'Umbrales y plazos',
    icon: <SlidersHorizontal className="h-[18px] w-[18px]" />,
    roles: ['Administrador'],
  },
  {
    to: '/admin/revision',
    label: 'Revisión de cuentas',
    icon: <Flag className="h-[18px] w-[18px]" />,
    roles: ['Administrador'],
  },
  {
    to: '/perfil',
    label: 'Mi perfil',
    icon: <UserRound className="h-[18px] w-[18px]" />,
    roles: ['Estudiante', 'Empleador'],
  },
]

export function AppShell() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [mobileOpen, setMobileOpen] = useState(false)

  if (!user) return null

  const visibleItems = navItems.filter((item) => !item.roles || item.roles.includes(user.role))

  const handleLogout = async () => {
    await logout()
    navigate('/login')
  }

  return (
    <div className="min-h-screen bg-paper">
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-[268px] flex-col border-r border-line bg-surface px-5 py-6 lg:flex">
        <Logo />
        <nav className="mt-9 flex flex-1 flex-col gap-1 overflow-y-auto">
          {visibleItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-2xl px-3.5 py-2.5 text-sm font-semibold transition',
                  isActive
                    ? 'bg-ink text-white shadow-sm'
                    : 'text-muted hover:bg-paper-2 hover:text-ink',
                )
              }
            >
              {item.icon}
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="mt-4 rounded-3xl bg-paper p-4">
          <p className="text-xs font-semibold uppercase tracking-wider text-muted">Sesión</p>
          <div className="mt-3 flex items-center gap-3">
            <Avatar name={user.fullName} size="sm" />
            <div className="min-w-0">
              <p className="truncate text-sm font-semibold text-ink">{user.fullName}</p>
              <p className="truncate text-xs text-muted">{roleLabel(user.role)}</p>
            </div>
          </div>
          <button
            type="button"
            onClick={handleLogout}
            className="mt-3 flex w-full items-center justify-center gap-2 rounded-full border border-line bg-surface py-2 text-xs font-semibold text-ink-soft transition hover:text-danger"
          >
            <LogOut className="h-3.5 w-3.5" /> Cerrar sesión
          </button>
        </div>
      </aside>

      <div className="lg:pl-[268px]">
        <header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b border-line bg-paper/85 px-4 backdrop-blur-md sm:px-6 lg:px-8">
          <div className="flex items-center gap-2 lg:hidden">
            <button
              type="button"
              onClick={() => setMobileOpen(true)}
              className="flex h-10 w-10 items-center justify-center rounded-full border border-line bg-surface"
              aria-label="Abrir menú"
            >
              <Menu className="h-5 w-5" />
            </button>
            <Logo />
          </div>
          <p className="hidden text-sm text-muted lg:block">
            {user.role === 'Administrador'
              ? 'Panel de administración'
              : user.role === 'Empleador'
                ? 'Encuentra talento estudiantil'
                : 'Tu próximo paso profesional empieza aquí'}
          </p>
          <div className="flex items-center gap-2">
            <NotificationBell />
            <DropdownMenu.Root>
              <DropdownMenu.Trigger asChild>
                <button
                  type="button"
                  className="flex items-center gap-2 rounded-full border border-line bg-surface py-1 pl-1 pr-2.5 transition hover:border-primary/40"
                >
                  <Avatar name={user.fullName} size="sm" className="h-8 w-8 rounded-full" />
                  <span className="hidden max-w-[140px] truncate text-sm font-semibold text-ink sm:block">
                    {user.firstName}
                  </span>
                  <ChevronDown className="h-3.5 w-3.5 text-muted" />
                </button>
              </DropdownMenu.Trigger>
              <DropdownMenu.Portal>
                <DropdownMenu.Content
                  align="end"
                  sideOffset={8}
                  className="z-50 w-56 rounded-2xl border border-line bg-surface p-1.5 shadow-float"
                >
                  <div className="px-3 py-2">
                    <p className="truncate text-sm font-semibold text-ink">{user.fullName}</p>
                    <p className="truncate text-xs text-muted">{user.email}</p>
                  </div>
                  <DropdownMenu.Separator className="my-1 h-px bg-line" />
                  {user.role !== 'Administrador' && (
                    <DropdownMenu.Item asChild>
                      <Link
                        to="/perfil"
                        className="flex cursor-pointer items-center gap-2 rounded-xl px-3 py-2 text-sm text-ink-soft outline-none hover:bg-paper focus:bg-paper"
                      >
                        <UserRound className="h-4 w-4" /> Mi perfil
                      </Link>
                    </DropdownMenu.Item>
                  )}
                  <DropdownMenu.Item
                    onSelect={() => void handleLogout()}
                    className="flex cursor-pointer items-center gap-2 rounded-xl px-3 py-2 text-sm text-danger outline-none hover:bg-danger-soft focus:bg-danger-soft"
                  >
                    <LogOut className="h-4 w-4" /> Cerrar sesión
                  </DropdownMenu.Item>
                </DropdownMenu.Content>
              </DropdownMenu.Portal>
            </DropdownMenu.Root>
          </div>
        </header>

        <main className="mx-auto w-full max-w-7xl px-4 py-6 sm:px-6 lg:px-8 lg:py-10">
          {user.isFlagged && (
            <div className="mb-6 flex items-start gap-3 rounded-2xl border border-accent/40 bg-accent-soft px-4 py-3 text-sm text-[#7a5208]">
              <Flag className="mt-0.5 h-4 w-4 shrink-0" />
              <p>
                Tu cuenta está en revisión por el equipo de Puente. Algunas acciones pueden estar
                limitadas mientras se resuelve.
              </p>
            </div>
          )}
          <Outlet />
        </main>
      </div>

      {mobileOpen && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div
            className="absolute inset-0 bg-ink/40 backdrop-blur-sm"
            onClick={() => setMobileOpen(false)}
          />
          <div className="absolute inset-y-0 left-0 flex w-[min(86vw,300px)] flex-col bg-surface p-5 shadow-float">
            <div className="flex items-center justify-between">
              <Logo />
              <button
                type="button"
                onClick={() => setMobileOpen(false)}
                className="rounded-full p-2 text-muted hover:bg-paper-2"
                aria-label="Cerrar menú"
              >
                <X className="h-5 w-5" />
              </button>
            </div>
            <nav className="mt-6 flex flex-1 flex-col gap-1 overflow-y-auto">
              {visibleItems.map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  onClick={() => setMobileOpen(false)}
                  className={({ isActive }) =>
                    cn(
                      'flex items-center gap-3 rounded-2xl px-3.5 py-3 text-sm font-semibold transition',
                      isActive ? 'bg-ink text-white' : 'text-muted hover:bg-paper-2 hover:text-ink',
                    )
                  }
                >
                  {item.icon}
                  {item.label}
                </NavLink>
              ))}
            </nav>
            <button
              type="button"
              onClick={() => void handleLogout()}
              className="mt-4 flex items-center justify-center gap-2 rounded-full border border-line py-3 text-sm font-semibold text-danger"
            >
              <LogOut className="h-4 w-4" /> Cerrar sesión
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

function roleLabel(role: Role) {
  if (role === 'Estudiante') return 'Estudiante'
  if (role === 'Empleador') return 'Empleador'
  return 'Administración'
}
