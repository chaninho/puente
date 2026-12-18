import {
  Children,
  Fragment,
  forwardRef,
  isValidElement,
  type ButtonHTMLAttributes,
  type ChangeEvent,
  type InputHTMLAttributes,
  type ReactNode,
  type TextareaHTMLAttributes,
} from 'react'
import * as DialogPrimitive from '@radix-ui/react-dialog'
import * as SelectPrimitive from '@radix-ui/react-select'
import { Link } from 'react-router-dom'
import { Check, ChevronDown, ChevronLeft, ChevronRight, Loader2, Star, X } from 'lucide-react'
import { cn } from '@/lib/cn'
import { initials } from '@/lib/format'

/* ---------------------------------- Button --------------------------------- */

type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'ghost' | 'danger' | 'accent'
type ButtonSize = 'sm' | 'md' | 'lg' | 'icon'

const buttonVariants: Record<ButtonVariant, string> = {
  primary:
    'bg-primary text-white shadow-[0_10px_25px_-12px_rgba(14,124,102,0.9)] hover:bg-primary-dark focus-visible:outline-primary',
  secondary: 'bg-ink text-white hover:bg-ink-soft focus-visible:outline-ink',
  outline: 'border border-line bg-surface text-ink hover:border-primary/40 hover:bg-primary-soft/40',
  ghost: 'text-ink-soft hover:bg-paper-2',
  danger: 'bg-danger text-white hover:bg-[#a93731] focus-visible:outline-danger',
  accent: 'bg-accent text-ink hover:bg-[#e8a933]',
}

const buttonSizes: Record<ButtonSize, string> = {
  sm: 'h-9 gap-1.5 px-3 text-sm',
  md: 'h-11 gap-2 px-5 text-sm',
  lg: 'h-12 gap-2 px-6 text-base',
  icon: 'h-10 w-10',
}

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant
  size?: ButtonSize
  loading?: boolean
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  { className, variant = 'primary', size = 'md', loading, disabled, children, ...props },
  ref,
) {
  return (
    <button
      ref={ref}
      className={cn(
        'inline-flex select-none items-center justify-center rounded-full font-semibold transition-all focus-visible:outline-2 focus-visible:outline-offset-2 disabled:pointer-events-none disabled:opacity-50',
        buttonVariants[variant],
        buttonSizes[size],
        className,
      )}
      disabled={disabled || loading}
      {...props}
    >
      {loading && <Loader2 className="h-4 w-4 animate-spin" aria-hidden />}
      {children}
    </button>
  )
})

/* ---------------------------------- Fields --------------------------------- */

export function Field({
  label,
  hint,
  error,
  children,
  className,
  htmlFor,
}: {
  label?: string
  hint?: string
  error?: string
  children: ReactNode
  className?: string
  htmlFor?: string
}) {
  return (
    <div className={cn('flex flex-col gap-1.5', className)}>
      {label && (
        <label htmlFor={htmlFor} className="text-sm font-semibold text-ink">
          {label}
        </label>
      )}
      {children}
      {hint && !error && <p className="text-xs text-muted">{hint}</p>}
      {error && <p className="text-xs font-medium text-danger">{error}</p>}
    </div>
  )
}

const controlClasses =
  'w-full rounded-2xl border border-line bg-surface px-4 text-sm text-ink shadow-[inset_0_1px_0_rgba(16,37,33,0.02)] outline-none transition placeholder:text-muted/70 focus:border-primary focus:ring-4 focus:ring-primary/10 disabled:cursor-not-allowed disabled:bg-paper-2/60'

export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(
  function Input({ className, ...props }, ref) {
    return <input ref={ref} className={cn(controlClasses, 'h-11', className)} {...props} />
  },
)

export const PickerInput = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(
  function PickerInput({ onClick, onKeyDown, className, ...props }, ref) {
    const clearSelection = () => {
      window.getSelection()?.removeAllRanges()
    }

    const openPicker = (input: HTMLInputElement) => {
      if (input.disabled || input.readOnly) return
      try {
        ;(input as HTMLInputElement & { showPicker?: () => void }).showPicker?.()
      } catch {
        // El navegador mantiene su comportamiento nativo como respaldo.
      }
      clearSelection()
      requestAnimationFrame(clearSelection)
    }

    return (
      <Input
        ref={ref}
        {...props}
        className={cn(className, 'picker-input')}
        onClick={(event) => {
          openPicker(event.currentTarget)
          onClick?.(event)
        }}
        onKeyDown={(event) => {
          if (event.key === 'Enter' || event.key === ' ') {
            event.preventDefault()
            openPicker(event.currentTarget)
          }
          onKeyDown?.(event)
        }}
      />
    )
  },
)

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(
  function Textarea({ className, ...props }, ref) {
    return <textarea ref={ref} className={cn(controlClasses, 'min-h-28 py-3', className)} {...props} />
  },
)

const EMPTY_SELECT_VALUE = '__puente_empty__'

interface SelectOption {
  value: string
  label: ReactNode
  textValue: string
  disabled?: boolean
}

interface SelectProps {
  id?: string
  name?: string
  value?: string | number
  defaultValue?: string | number
  onChange?: (event: ChangeEvent<HTMLSelectElement>) => void
  disabled?: boolean
  className?: string
  children?: ReactNode
  placeholder?: string
  required?: boolean
  'aria-label'?: string
  'aria-labelledby'?: string
}

function nodeToText(node: ReactNode): string {
  if (typeof node === 'string' || typeof node === 'number') return String(node)
  if (Array.isArray(node)) return node.map(nodeToText).join('')
  if (isValidElement<{ children?: ReactNode }>(node)) return nodeToText(node.props.children)
  return ''
}

function collectOptions(children: ReactNode): SelectOption[] {
  const options: SelectOption[] = []

  Children.forEach(children, (child) => {
    if (!isValidElement(child)) return

    if (child.type === Fragment || child.type === 'optgroup') {
      options.push(...collectOptions((child.props as { children?: ReactNode }).children))
      return
    }

    if (child.type !== 'option') return

    const props = child.props as {
      value?: string | number
      disabled?: boolean
      children?: ReactNode
    }
    const rawValue = props.value === undefined ? '' : String(props.value)
    const textValue = nodeToText(props.children) || rawValue

    options.push({
      value: rawValue === '' ? EMPTY_SELECT_VALUE : rawValue,
      label: props.children,
      textValue,
      disabled: props.disabled,
    })
  })

  return options
}

const normalizeSelectValue = (value: string | number | undefined) => {
  if (value === undefined) return undefined
  const normalized = String(value)
  return normalized === '' ? EMPTY_SELECT_VALUE : normalized
}

export function Select({
  id,
  name,
  value,
  defaultValue,
  onChange,
  disabled,
  className,
  children,
  placeholder = 'Selecciona…',
  required,
  'aria-label': ariaLabel,
  'aria-labelledby': ariaLabelledBy,
}: SelectProps) {
  const options = collectOptions(children)

  return (
    <SelectPrimitive.Root
      name={name}
      value={normalizeSelectValue(value)}
      defaultValue={normalizeSelectValue(defaultValue)}
      onValueChange={(next) =>
        onChange?.({
          target: { value: next === EMPTY_SELECT_VALUE ? '' : next },
        } as ChangeEvent<HTMLSelectElement>)
      }
      disabled={disabled}
      required={required}
    >
      <SelectPrimitive.Trigger
        id={id}
        aria-label={ariaLabel}
        aria-labelledby={ariaLabelledBy}
        className={cn(
          controlClasses,
          'flex h-11 items-center justify-between gap-2 pr-3 text-left data-[placeholder]:text-muted',
          className,
        )}
      >
        <SelectPrimitive.Value placeholder={placeholder} className="truncate" />
        <SelectPrimitive.Icon asChild>
          <ChevronDown className="h-4 w-4 shrink-0 text-muted" />
        </SelectPrimitive.Icon>
      </SelectPrimitive.Trigger>

      <SelectPrimitive.Portal>
        <SelectPrimitive.Content
          position="popper"
          align="start"
          sideOffset={6}
          collisionPadding={12}
          className="z-[60] max-h-72 min-w-[var(--radix-select-trigger-width)] overflow-hidden rounded-2xl border border-line bg-surface shadow-float"
        >
          <SelectPrimitive.Viewport className="max-h-72 overflow-y-auto p-1">
            {options.map((option) => (
              <SelectPrimitive.Item
                key={option.value}
                value={option.value}
                disabled={option.disabled}
                textValue={option.textValue}
                className="relative flex cursor-pointer select-none items-center rounded-xl py-2 pl-8 pr-3 text-sm text-ink outline-none transition data-[disabled]:pointer-events-none data-[disabled]:opacity-50 data-[highlighted]:bg-primary-soft data-[highlighted]:text-primary-dark"
              >
                <span className="absolute left-2 flex h-4 w-4 items-center justify-center">
                  <SelectPrimitive.ItemIndicator>
                    <Check className="h-4 w-4 text-primary" />
                  </SelectPrimitive.ItemIndicator>
                </span>
                <SelectPrimitive.ItemText>{option.label}</SelectPrimitive.ItemText>
              </SelectPrimitive.Item>
            ))}
          </SelectPrimitive.Viewport>
        </SelectPrimitive.Content>
      </SelectPrimitive.Portal>
    </SelectPrimitive.Root>
  )
}

export function Checkbox({
  label,
  description,
  className,
  ...props
}: InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; description?: string }) {
  return (
    <label className={cn('flex cursor-pointer items-start gap-3 rounded-2xl p-1', className)}>
      <input
        type="checkbox"
        className="mt-0.5 h-5 w-5 shrink-0 cursor-pointer appearance-none rounded-md border border-line bg-surface transition checked:border-primary checked:bg-primary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
        {...props}
      />
      <span className="text-sm leading-snug text-ink-soft">
        <span className="font-medium text-ink">{label}</span>
        {description && <span className="mt-0.5 block text-xs text-muted">{description}</span>}
      </span>
    </label>
  )
}

/* ---------------------------------- Layout --------------------------------- */

export function Card({
  className,
  children,
  to,
  linkLabel,
  ...props
}: React.HTMLAttributes<HTMLDivElement> & { to?: string; linkLabel?: string }) {
  return (
    <div
      className={cn(
        'rounded-3xl border border-line/80 bg-surface shadow-card',
        to && 'relative',
        className,
      )}
      {...props}
    >
      {children}
      {to && (
        <Link
          to={to}
          aria-label={linkLabel ?? 'Ver detalle'}
          className="absolute inset-0 rounded-3xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
        />
      )}
    </div>
  )
}

export function SectionHeader({
  eyebrow,
  title,
  description,
  action,
  className,
}: {
  eyebrow?: string
  title: string
  description?: string
  action?: ReactNode
  className?: string
}) {
  return (
    <div className={cn('flex flex-wrap items-end justify-between gap-4', className)}>
      <div>
        {eyebrow && (
          <p className="mb-2 text-xs font-bold uppercase tracking-[0.18em] text-primary">{eyebrow}</p>
        )}
        <h1 className="font-display text-3xl font-semibold tracking-tight text-ink sm:text-4xl">
          {title}
        </h1>
        {description && <p className="mt-2 max-w-2xl text-sm text-muted">{description}</p>}
      </div>
      {action}
    </div>
  )
}

/* ---------------------------------- Feedback -------------------------------- */

type Tone = 'primary' | 'neutral' | 'success' | 'warn' | 'danger' | 'info'

const toneClasses: Record<Tone, string> = {
  primary: 'bg-primary-soft text-primary-dark',
  neutral: 'bg-paper-2 text-ink-soft',
  success: 'bg-success-soft text-success',
  warn: 'bg-accent-soft text-[#8a5c07]',
  danger: 'bg-danger-soft text-danger',
  info: 'bg-info-soft text-info',
}

export function Badge({
  tone = 'neutral',
  className,
  children,
}: {
  tone?: Tone
  className?: string
  children: ReactNode
}) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-semibold',
        toneClasses[tone],
        className,
      )}
    >
      {children}
    </span>
  )
}

export function Alert({
  tone = 'info',
  title,
  children,
  className,
}: {
  tone?: Tone
  title?: string
  children?: ReactNode
  className?: string
}) {
  return (
    <div className={cn('rounded-2xl px-4 py-3 text-sm', toneClasses[tone], className)}>
      {title && <p className="font-semibold">{title}</p>}
      {children && <div className={cn(title && 'mt-1', 'leading-relaxed')}>{children}</div>}
    </div>
  )
}

export function Spinner({ className }: { className?: string }) {
  return <Loader2 className={cn('h-5 w-5 animate-spin text-primary', className)} aria-label="Cargando" />
}

export function PageLoader() {
  return (
    <div className="flex min-h-[50vh] items-center justify-center">
      <Spinner className="h-8 w-8" />
    </div>
  )
}

export function EmptyState({
  icon,
  title,
  description,
  action,
}: {
  icon?: ReactNode
  title: string
  description?: string
  action?: ReactNode
}) {
  return (
    <div className="flex flex-col items-center justify-center rounded-3xl border border-dashed border-line bg-paper/60 px-6 py-16 text-center">
      {icon && (
        <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-primary-soft text-primary">
          {icon}
        </div>
      )}
      <h3 className="font-display text-lg font-semibold text-ink">{title}</h3>
      {description && <p className="mt-2 max-w-md text-sm text-muted">{description}</p>}
      {action && <div className="mt-6">{action}</div>}
    </div>
  )
}

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn('animate-pulse rounded-xl bg-paper-2', className)} />
}

/* ---------------------------------- Avatar --------------------------------- */

export function Avatar({
  name,
  size = 'md',
  className,
}: {
  name: string
  size?: 'sm' | 'md' | 'lg' | 'xl'
  className?: string
}) {
  const sizes = {
    sm: 'h-9 w-9 text-xs',
    md: 'h-11 w-11 text-sm',
    lg: 'h-16 w-16 text-lg',
    xl: 'h-24 w-24 text-2xl',
  }
  return (
    <div
      className={cn(
        'flex shrink-0 items-center justify-center rounded-2xl bg-gradient-to-br from-primary to-primary-dark font-display font-bold text-white',
        sizes[size],
        className,
      )}
      aria-hidden
    >
      {initials(name) || 'P'}
    </div>
  )
}

/* --------------------------------- Rating ---------------------------------- */

export function RatingStars({ value, className }: { value: number | null; className?: string }) {
  if (value == null) {
    return <span className={cn('text-xs text-muted', className)}>Sin calificaciones</span>
  }
  return (
    <span className={cn('inline-flex items-center gap-1 text-sm font-semibold text-ink', className)}>
      <Star className="h-4 w-4 fill-accent text-accent" />
      {value.toFixed(1)}
    </span>
  )
}

/* -------------------------------- Pagination ------------------------------- */

export function Pagination({
  page,
  totalPages,
  onChange,
}: {
  page: number
  totalPages: number
  onChange: (page: number) => void
}) {
  if (totalPages <= 1) return null
  return (
    <div className="flex items-center justify-center gap-3 pt-4">
      <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        <ChevronLeft className="h-4 w-4" /> Anterior
      </Button>
      <span className="text-sm text-muted">
        Página <strong className="text-ink">{page}</strong> de {totalPages}
      </span>
      <Button
        variant="outline"
        size="sm"
        disabled={page >= totalPages}
        onClick={() => onChange(page + 1)}
      >
        Siguiente <ChevronRight className="h-4 w-4" />
      </Button>
    </div>
  )
}

/* ---------------------------------- Dialog --------------------------------- */

export function Modal({
  open,
  onOpenChange,
  title,
  description,
  children,
  footer,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  description?: string
  children?: ReactNode
  footer?: ReactNode
}) {
  return (
    <DialogPrimitive.Root open={open} onOpenChange={onOpenChange}>
      <DialogPrimitive.Portal>
        <DialogPrimitive.Overlay className="fixed inset-0 z-50 bg-ink/40 backdrop-blur-sm data-[state=open]:animate-in-fade" />
        <DialogPrimitive.Content className="fixed left-1/2 top-1/2 z-50 w-[calc(100%-2rem)] max-w-lg -translate-x-1/2 -translate-y-1/2 rounded-3xl border border-line bg-surface p-6 shadow-float focus:outline-none">
          <div className="flex items-start justify-between gap-4">
            <div>
              <DialogPrimitive.Title className="font-display text-xl font-semibold text-ink">
                {title}
              </DialogPrimitive.Title>
              {description && (
                <DialogPrimitive.Description className="mt-1 text-sm text-muted">
                  {description}
                </DialogPrimitive.Description>
              )}
            </div>
            <DialogPrimitive.Close className="rounded-full p-2 text-muted transition hover:bg-paper-2 hover:text-ink">
              <X className="h-4 w-4" />
            </DialogPrimitive.Close>
          </div>
          {children && <div className="mt-5">{children}</div>}
          {footer && <div className="mt-6 flex justify-end gap-2">{footer}</div>}
        </DialogPrimitive.Content>
      </DialogPrimitive.Portal>
    </DialogPrimitive.Root>
  )
}

/* ---------------------------------- Tabs ----------------------------------- */

export function Tabs<T extends string>({
  value,
  onChange,
  items,
  className,
}: {
  value: T
  onChange: (value: T) => void
  items: { value: T; label: string; count?: number }[]
  className?: string
}) {
  return (
    <div className={cn('flex flex-wrap gap-1 rounded-full border border-line bg-surface p-1', className)}>
      {items.map((item) => (
        <button
          key={item.value}
          type="button"
          onClick={() => onChange(item.value)}
          className={cn(
            'rounded-full px-4 py-2 text-sm font-semibold transition',
            value === item.value
              ? 'bg-ink text-white shadow-sm'
              : 'text-muted hover:bg-paper-2 hover:text-ink',
          )}
        >
          {item.label}
          {item.count != null && (
            <span className={cn('ml-1.5 text-xs', value === item.value ? 'text-white/70' : 'text-muted')}>
              {item.count}
            </span>
          )}
        </button>
      ))}
    </div>
  )
}
