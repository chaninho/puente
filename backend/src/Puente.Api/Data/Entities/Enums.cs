namespace Puente.Api.Data.Entities;

public enum AccountStatus
{
    Activa = 0,
    Suspendida = 1,
    Bloqueada = 2,
}

public enum EmployerType
{
    PersonaNatural = 0,
    Empresa = 1,
}

public enum InstitutionType
{
    Universidad = 0,
    InstitutoProfesional = 1,
    CentroFormacionTecnica = 2,
}

public enum OfferType
{
    Puntual = 0,
    Fija = 1,
}

public enum PaymentUnit
{
    Hora = 0,
    Dia = 1,
    Semana = 2,
    Mes = 3,
    Total = 4,
}

public enum OfferStatus
{
    Abierta = 0,
    Cerrada = 1,
}

public enum ApplicationStatus
{
    Pendiente = 0,
    Aceptada = 1,
    Rechazada = 2,
    Cancelada = 3,
}

public enum ProposalOrigin
{
    Postulacion = 0,
    InteresDirecto = 1,
}

public enum ProposalStatus
{
    Pendiente = 0,
    Aceptada = 1,
    Rechazada = 2,
    Expirada = 3,
}

public enum ConnectionStatus
{
    EnCurso = 0,
    Finalizado = 1,
    SinRespuesta = 2,
}

public enum ConnectionModality
{
    Oferta = 0,
    SeleccionDirecta = 1,
}

public enum TagTargetRole
{
    Estudiante = 0,
    Empleador = 1,
}

public enum TagType
{
    Positiva = 0,
    Negativa = 1,
}

public enum PenaltyType
{
    Advertencia = 0,
    SuspensionTemporal = 1,
    SuspensionPermanente = 2,
}

public enum FileKind
{
    Certificado = 0,
    Foto = 1,
}

public enum ReviewStatus
{
    Pendiente = 0,
    Revisada = 1,
    Aprobada = 2,
    Rechazada = 3,
}

public enum NotificationType
{
    PropuestaRecibida = 0,
    PropuestaAceptada = 1,
    PropuestaRechazada = 2,
    ConexionCreada = 3,
    ContactoPendiente = 4,
    AcuerdoPendiente = 5,
    CalificacionDisponible = 6,
    Penalizacion = 7,
    CuentaRevisada = 8,
    PostulacionRecibida = 9,
}

public enum QuotaType
{
    Inicial = 0,
    Mensual = 1,
    Pack = 2,
    Suscripcion = 3,
}

public enum SubscriptionStatus
{
    Inactiva = 0,
    Activa = 1,
    PagoPendiente = 2,
    Cancelada = 3,
}

public enum BillingEventStatus
{
    Pendiente = 0,
    Procesado = 1,
    Fallido = 2,
}
