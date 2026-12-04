namespace Puente.Api.Common;

/// <summary>
/// Límites compartidos entre el filtro de tamaño de la petición y la validación del archivo.
/// El request deja margen para el multipart y los campos del formulario.
/// </summary>
public static class FileLimits
{
    public const long PhotoMaxBytes = 10L * 1024 * 1024;
    public const long CertificateMaxBytes = 15L * 1024 * 1024;

    public const long PhotoRequestMaxBytes = 12L * 1024 * 1024;
    public const long CertificateRequestMaxBytes = 18L * 1024 * 1024;
}
