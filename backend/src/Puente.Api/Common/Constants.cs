namespace Puente.Api.Common;

public static class RoleNames
{
    public const string Estudiante = "Estudiante";
    public const string Empleador = "Empleador";
    public const string Administrador = "Administrador";

    public static readonly string[] All = [Estudiante, Empleador, Administrador];
}

public static class PolicyNames
{
    public const string Estudiante = "SoloEstudiante";
    public const string Empleador = "SoloEmpleador";
    public const string Administrador = "SoloAdministrador";
    public const string EstudianteOAdmin = "EstudianteOAdmin";
    public const string EmpleadorOAdmin = "EmpleadorOAdmin";
    public const string Autenticado = "Autenticado";
}

public static class ConfigKeys
{
    public const string GateDiasEspera = "Gate.DiasEspera";
    public const string SinRespuestaDias = "Conexion.SinRespuestaDias";
    public const string CalificacionVentanaDias = "Calificacion.VentanaDias";
    public const string CalificacionEsperaDias = "Calificacion.EsperaDias";
    public const string PenalizacionAdvertenciaUmbral = "Penalizacion.AdvertenciaUmbral";
    public const string PenalizacionSuspensionUmbral = "Penalizacion.SuspensionUmbral";
    public const string PenalizacionSuspensionDias = "Penalizacion.SuspensionDias";
    public const string PenalizacionPermanenteUmbral = "Penalizacion.PermanenteUmbral";
    public const string CuentaSospechosaPalabras = "Cuenta.Sospechosa.Palabras";

    // Cupos (post-MVP). Con Cupos.Habilitado=false el prototipo no limita nada.
    public const string CuposHabilitado = "Cupos.Habilitado";
    public const string CuposInicialesGratis = "Cupos.InicialesGratis";
    public const string CuposMensualesGratis = "Cupos.MensualesGratis";
    public const string CuposPrecioSuscripcionCLP = "Cupos.PrecioSuscripcionCLP";
    public const string CuposPrecioPackCLP = "Cupos.PrecioPackCLP";
    public const string CuposPackCantidad = "Cupos.PackCantidad";
}
