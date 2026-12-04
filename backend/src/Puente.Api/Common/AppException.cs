namespace Puente.Api.Common;

public class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(string message, int statusCode = StatusCodes.Status400BadRequest, string code = "bad_request")
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}

public sealed class NotFoundException(string message = "El recurso no existe.")
    : AppException(message, StatusCodes.Status404NotFound, "not_found");

public sealed class ConflictException(string message = "La operación entra en conflicto con el estado actual.")
    : AppException(message, StatusCodes.Status409Conflict, "conflict");

public sealed class ForbiddenException(
    string message = "No tienes permisos para realizar esta acción.",
    string code = "forbidden")
    : AppException(message, StatusCodes.Status403Forbidden, code);

public sealed class UnauthorizedException(string message = "Credenciales inválidas o sesión expirada.")
    : AppException(message, StatusCodes.Status401Unauthorized, "unauthorized");

public sealed class ValidationAppException(string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : AppException(message, StatusCodes.Status400BadRequest, "validation_error")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ?? new Dictionary<string, string[]>();
}
