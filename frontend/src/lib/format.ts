import { format, formatDistanceToNow, isToday, isYesterday, parseISO } from 'date-fns'
import { es } from 'date-fns/locale'
import type {
  ConnectionStatus,
  EmployerType,
  InstitutionType,
  OfferStatus,
  OfferType,
  PaymentUnit,
  ProposalStatus,
  TagType,
} from './types'

export const dayNames = [
  'Lunes',
  'Martes',
  'Miércoles',
  'Jueves',
  'Viernes',
  'Sábado',
  'Domingo',
]

export const dayShort = ['Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom']

export const paymentUnitLabel: Record<PaymentUnit, string> = {
  Hora: 'por hora',
  Dia: 'por día',
  Semana: 'por semana',
  Mes: 'al mes',
  Total: 'total',
}

export const offerTypeLabel: Record<OfferType, string> = {
  Puntual: 'Trabajo puntual',
  Fija: 'Trabajo fijo',
}

export const employerTypeLabel: Record<EmployerType, string> = {
  PersonaNatural: 'Persona natural',
  Empresa: 'Empresa',
}

export const institutionTypeLabel: Record<InstitutionType, string> = {
  Universidad: 'Universidad',
  InstitutoProfesional: 'Instituto profesional',
  CentroFormacionTecnica: 'Centro de formación técnica',
}

export const tagTypeLabel: Record<TagType, string> = {
  Positiva: 'Positiva',
  Negativa: 'Negativa',
}

export const offerStatusLabel: Record<OfferStatus, string> = {
  Abierta: 'Abierta',
  Cerrada: 'Cerrada',
}

export const connectionStatusLabel: Record<ConnectionStatus, string> = {
  EnCurso: 'En curso',
  Finalizado: 'Concretada',
  SinRespuesta: 'Sin respuesta',
}

export const proposalStatusLabel: Record<ProposalStatus, string> = {
  Pendiente: 'Pendiente',
  Aceptada: 'Aceptada',
  Rechazada: 'Rechazada',
  Expirada: 'Expirada',
}

export function money(value: number | null | undefined, unit?: PaymentUnit | null) {
  if (value == null) return 'A convenir'
  const formatted = new Intl.NumberFormat('es-CL', {
    style: 'currency',
    currency: 'CLP',
    maximumFractionDigits: 0,
  }).format(value)
  return unit ? `${formatted} ${paymentUnitLabel[unit]}` : formatted
}

export function dateLong(value: string | null | undefined) {
  if (!value) return '—'
  return format(parseISO(value), "d 'de' MMMM 'de' yyyy", { locale: es })
}

export function dateShort(value: string | null | undefined) {
  if (!value) return '—'
  return format(parseISO(value), 'd MMM yyyy', { locale: es })
}

export function dateTime(value: string | null | undefined) {
  if (!value) return '—'
  return format(parseISO(value), "d MMM yyyy · HH:mm", { locale: es })
}

export function relative(value: string | null | undefined) {
  if (!value) return '—'
  const date = parseISO(value)
  if (isToday(date)) return `Hoy, ${format(date, 'HH:mm')}`
  if (isYesterday(date)) return `Ayer, ${format(date, 'HH:mm')}`
  return formatDistanceToNow(date, { addSuffix: true, locale: es })
}

export function timeRange(start: string, end: string) {
  return `${start.slice(0, 5)} – ${end.slice(0, 5)}`
}

export function initials(name: string) {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')
}

export function pluralize(count: number, singular: string, plural: string) {
  return count === 1 ? singular : plural
}
