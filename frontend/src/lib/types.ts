export type Role = 'Estudiante' | 'Empleador' | 'Administrador'

export type AccountStatus = 'Activa' | 'Suspendida' | 'Bloqueada'
export type EmployerType = 'PersonaNatural' | 'Empresa'
export type InstitutionType = 'Universidad' | 'InstitutoProfesional' | 'CentroFormacionTecnica'
export type OfferType = 'Puntual' | 'Fija'
export type PaymentUnit = 'Hora' | 'Dia' | 'Semana' | 'Mes' | 'Total'
export type OfferStatus = 'Abierta' | 'Cerrada'
export type ApplicationStatus = 'Pendiente' | 'Aceptada' | 'Rechazada' | 'Cancelada'
export type ProposalOrigin = 'Postulacion' | 'InteresDirecto'
export type ProposalStatus = 'Pendiente' | 'Aceptada' | 'Rechazada' | 'Expirada'
export type ConnectionStatus = 'EnCurso' | 'Finalizado' | 'SinRespuesta'
export type ConnectionModality = 'Oferta' | 'SeleccionDirecta'
export type TagTargetRole = 'Estudiante' | 'Empleador'
export type TagType = 'Positiva' | 'Negativa'
export type FileKind = 'Certificado' | 'Foto'
export type ReviewStatus = 'Pendiente' | 'Revisada' | 'Aprobada' | 'Rechazada'
export type NotificationType =
  | 'PropuestaRecibida'
  | 'PropuestaAceptada'
  | 'PropuestaRechazada'
  | 'ConexionCreada'
  | 'ContactoPendiente'
  | 'AcuerdoPendiente'
  | 'CalificacionDisponible'
  | 'Penalizacion'
  | 'CuentaRevisada'
  | 'PostulacionRecibida'

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
  hasPrevious: boolean
  hasNext: boolean
}

export interface UserSummary {
  id: string
  email: string
  phone: string | null
  firstName: string
  lastName: string
  fullName: string
  role: Role
  status: AccountStatus
  isFlagged: boolean
  hasStudentProfile: boolean
  hasEmployerProfile: boolean
  employerType: EmployerType | null
  employerDisplayName: string | null
  suspensionMessage: string | null
  emailConfirmed: boolean
}

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  expiresInSeconds: number
  user: UserSummary
}

export interface EmailVerificationChallenge {
  requiresEmailVerification: true
  email: string
  expiresInSeconds: number
  resendCooldownSeconds: number
}

export type AuthResult = AuthResponse | EmailVerificationChallenge

export function isEmailVerificationChallenge(
  result: unknown,
): result is EmailVerificationChallenge {
  return (
    typeof result === 'object' &&
    result !== null &&
    'requiresEmailVerification' in result &&
    result.requiresEmailVerification === true
  )
}

export interface CommuneOption {
  id: string
  name: string
  region: string
}

export interface NamedItem {
  id: string
  name: string
}

export interface Institution {
  id: string
  name: string
  type: InstitutionType
  domains: string[]
}

export interface Tag {
  id: string
  text: string
  targetRole: TagTargetRole
  type: TagType
}

export interface AvailabilityItem {
  dayOfWeek: number
  startTime: string
  endTime: string
}

export interface TagCount {
  tagId: string
  text: string
  type: TagType
  count: number
}

export interface Reputation {
  average: number | null
  count: number
  tags: TagCount[]
  negativeTagCount: number
  isRestricted: boolean
  restrictionMessage: string | null
}

export interface StudentMe {
  userId: string
  email: string
  phone: string | null
  firstName: string
  lastName: string
  institutionId: string
  institution: string
  careerId: string
  career: string
  communeId: string | null
  commune: string | null
  certificateFolio: string | null
  biography: string | null
  photoFileId: string | null
  certificateFileId: string | null
  studentVerifiedAt: string | null
  categories: NamedItem[]
  languages: NamedItem[]
  availabilities: AvailabilityItem[]
  reputation: Reputation
  isFlagged: boolean
  flagReason: string | null
  createdAt: string
}

export interface StudentPublic {
  id: string
  connectionId: string | null
  photoFileId: string | null
  firstName: string
  lastNameInitial: string
  commune: string | null
  institution: string
  career: string
  categories: NamedItem[]
  languages: NamedItem[]
  availabilities: AvailabilityItem[]
  reputation: Reputation
  recentlyActive: boolean
  isStudentVerified: boolean
}

export interface EmployerMe {
  userId: string
  email: string
  phone: string | null
  type: EmployerType
  rut: string
  businessName: string | null
  legalName: string | null
  firstName: string | null
  lastName: string | null
  communeId: string | null
  commune: string | null
  reputation: Reputation
  isFlagged: boolean
  flagReason: string | null
  createdAt: string
}

export interface EmployerMinimal {
  id: string
  type: EmployerType
  displayName: string
  commune: string | null
  reputation: Reputation
  createdAt: string
}

export interface OfferListItem {
  id: string
  title: string
  type: OfferType
  description: string
  categories: NamedItem[]
  careers: NamedItem[]
  commune: NamedItem
  employer: EmployerMinimal
  amount: number | null
  paymentUnit: PaymentUnit | null
  isNegotiable: boolean
  isIndefinite: boolean
  isScheduleFlexible: boolean
  startDate: string | null
  endDate: string | null
  approximateDuration: string | null
  workDaysCount: number | null
  status: OfferStatus
  createdAt: string
  applicationCount: number
  hasApplied: boolean
  myApplicationStatus: ApplicationStatus | null
  availabilityMatch: boolean | null
}

export interface OfferDetail extends OfferListItem {
  availabilities: AvailabilityItem[]
  isOwner: boolean
  canApply: boolean
}

export interface Application {
  id: string
  offerId: string
  offerTitle: string
  student: StudentPublic
  status: ApplicationStatus
  createdAt: string
  proposalId: string | null
}

export interface ApplicationSummary {
  id: string
  offerId: string
  offerTitle: string
  offerStatus: OfferStatus
  status: ApplicationStatus
  createdAt: string
  proposalId: string | null
}

export interface Proposal {
  id: string
  origin: ProposalOrigin
  offerId: string | null
  offerTitle: string | null
  student: StudentPublic
  employer: EmployerMinimal
  status: ProposalStatus
  estimatedContactTime: string | null
  createdAt: string
  respondedAt: string | null
}

export interface MyRating {
  score: number | null
  tagId: string | null
  tagText: string | null
  tagType: TagType | null
  updatedAt: string | null
}

export interface ConnectionPermissions {
  canRespondContact: boolean
  canConfirmAgreement: boolean
  canRate: boolean
  canAcceptNewConnection: boolean
  canPublishOffer: boolean
  gateMessage: string | null
}

export interface ConnectionListItem {
  id: string
  status: ConnectionStatus
  modality: ConnectionModality
  offerId: string | null
  offerTitle: string | null
  student: StudentPublic
  employer: EmployerMinimal
  createdAt: string
  acceptedAt: string
  ratingAvailableAt: string | null
  bothRated: boolean
  myRating: MyRating | null
  counterpartDisplayName: string
  counterpartInitials: string
  deadlineAt: string | null
  lastEvent: string | null
}

export interface StudentPrivateContact {
  fullName: string
  email: string
  phone: string | null
  biography: string | null
  photoFileId: string | null
  certificateFileId: string | null
  certificateFolio: string | null
}

export interface ConnectionDetail {
  id: string
  status: ConnectionStatus
  modality: ConnectionModality
  offerId: string | null
  offerTitle: string | null
  estimatedContactTime: string | null
  student: StudentPublic
  employer: EmployerMinimal
  createdAt: string
  acceptedAt: string
  contactResponseAvailableAt: string | null
  studentContacted: boolean | null
  studentRespondedAt: string | null
  employerAgreement: boolean | null
  employerRespondedAt: string | null
  ratingAvailableAt: string | null
  finishedAt: string | null
  closeReason: string | null
  deadlineAt: string | null
  studentContact: StudentPrivateContact | null
  myRating: MyRating | null
  counterpartRating: MyRating | null
  permissions: ConnectionPermissions
}

export interface GateStatus {
  canAcceptConnections: boolean
  canPublishOffers: boolean
  message: string | null
}

export interface FileInfo {
  id: string
  kind: FileKind
  originalName: string
  contentType: string
  sizeBytes: number
  createdAt: string
}

export interface Notification {
  id: string
  type: NotificationType
  title: string
  body: string
  link: string | null
  isRead: boolean
  createdAt: string
}

export interface NotificationsResponse {
  items: Notification[]
  unreadCount: number
}

export interface Settings {
  values: Record<string, string>
}

export interface FlaggedAccount {
  reviewId: string
  userId: string
  fullName: string
  email: string
  role: Role
  employerType: EmployerType | null
  reason: string
  status: ReviewStatus
  createdAt: string
  reviewedAt: string | null
  notes: string | null
}

export interface AdminStats {
  totalUsers: number
  students: number
  employers: number
  openOffers: number
  activeConnections: number
  pendingReviews: number
}
