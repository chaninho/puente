import { Link } from 'react-router-dom'
import { cn } from '@/lib/cn'

export function Logo({ className, light = false }: { className?: string; light?: boolean }) {
  return (
    <Link to="/" className={cn('group inline-flex items-center gap-2.5', className)}>
      <span
        className={cn(
          'relative flex h-10 w-10 items-center justify-center overflow-hidden rounded-2xl transition-transform group-hover:-rotate-3',
          light ? 'bg-white/15 text-white' : 'bg-primary text-white',
        )}
        aria-hidden
      >
        <svg viewBox="0 0 24 24" fill="none" className="h-6 w-6">
          <path
            d="M3 17c3.5 0 4.5-8 8-8s4.5 8 8 8"
            stroke="currentColor"
            strokeWidth="2.2"
            strokeLinecap="round"
          />
          <path d="M3 17h18" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" />
          <circle cx="11" cy="9" r="1.8" fill="currentColor" />
        </svg>
      </span>
      <span className={cn('font-display text-xl font-bold tracking-tight', light ? 'text-white' : 'text-ink')}>
        puente
      </span>
    </Link>
  )
}
