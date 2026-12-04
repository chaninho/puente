using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;
using Puente.Api.Storage;

namespace Puente.Api.Services;

public interface IFileService
{
    Task<FileDto> UploadAsync(
        Guid userId,
        FileKind kind,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<(Stream Stream, string ContentType, string FileName)> DownloadAsync(
        Guid userId,
        string role,
        Guid fileId,
        CancellationToken cancellationToken = default);
}

public sealed class FileService(
    IRepository<StoredFile> storedFiles,
    IRepository<StudentProfile> students,
    IRepository<Connection> connections,
    IFileStorage storage,
    IUnitOfWork unitOfWork,
    ILogger<FileService> logger) : IFileService
{
    private static readonly HashSet<string> CertificateTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/png",
    };

    private static readonly HashSet<string> PhotoTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png",
    };


    public async Task<FileDto> UploadAsync(
        Guid userId,
        FileKind kind,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        var student = await students.Query()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new ForbiddenException("Solo un estudiante puede subir certificados o fotografías.");

        var maxBytes = kind == FileKind.Certificado
            ? FileLimits.CertificateMaxBytes
            : FileLimits.PhotoMaxBytes;

        if (length <= 0)
            throw FieldError("file", "El archivo está vacío.");

        if (length > maxBytes)
        {
            var maxMb = maxBytes / (1024 * 1024);
            throw FieldError("file", $"El archivo supera el máximo permitido de {maxMb} MB.");
        }

        var effectiveType = string.IsNullOrWhiteSpace(contentType)
            ? GuessContentType(fileName)
            : contentType.Split(';')[0].Trim().ToLowerInvariant();

        var allowed = kind == FileKind.Certificado ? CertificateTypes : PhotoTypes;
        if (!allowed.Contains(effectiveType))
        {
            throw FieldError("file", kind == FileKind.Certificado
                ? "El certificado debe ser PDF, JPG o PNG."
                : "La fotografía debe ser JPG o PNG.");
        }

        if (!await MatchesSignatureAsync(content, effectiveType, cancellationToken))
            throw FieldError("file", "El contenido del archivo no corresponde a su formato real.");

        if (content.CanSeek) content.Position = 0;

        var extension = effectiveType switch
        {
            "application/pdf" => ".pdf",
            "image/png" => ".png",
            _ => ".jpg",
        };

        var objectKey = $"students/{userId}/{kind.ToString().ToLowerInvariant()}/{Guid.NewGuid():N}{extension}";
        var uploaded = false;

        try
        {
            await storage.UploadAsync(objectKey, content, effectiveType, cancellationToken);
            uploaded = true;

            var stored = new StoredFile
            {
                OwnerUserId = userId,
                Kind = kind,
                ObjectKey = objectKey,
                OriginalName = Path.GetFileName(fileName),
                ContentType = effectiveType,
                SizeBytes = length,
            };

            await storedFiles.AddAsync(stored, cancellationToken);

            var previousKey = kind == FileKind.Certificado ? student.CertificateFileId : student.PhotoFileId;

            if (kind == FileKind.Certificado)
                student.CertificateFileId = stored.Id;
            else
                student.PhotoFileId = stored.Id;

            student.UpdatedAt = DateTime.UtcNow;

            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (previousKey is { } previousId)
            {
                var previous = await storedFiles.QueryNoTracking()
                    .FirstOrDefaultAsync(f => f.Id == previousId, cancellationToken);

                if (previous is not null && previous.ObjectKey != objectKey)
                {
                    await storage.DeleteAsync(previous.ObjectKey, cancellationToken);
                    var tracked = await storedFiles.Query()
                        .FirstOrDefaultAsync(f => f.Id == previousId, cancellationToken);
                    if (tracked is not null) storedFiles.Remove(tracked);
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                }
            }

            logger.LogInformation("Archivo {Kind} subido para {UserId}", kind, userId);

            return new FileDto(
                stored.Id,
                stored.Kind,
                stored.OriginalName,
                stored.ContentType,
                stored.SizeBytes,
                stored.CreatedAt);
        }
        catch
        {
            if (uploaded)
            {
                try
                {
                    await storage.DeleteAsync(objectKey, CancellationToken.None);
                }
                catch (Exception cleanupError)
                {
                    logger.LogWarning(cleanupError, "No se pudo limpiar el objeto huérfano {ObjectKey}", objectKey);
                }
            }

            throw;
        }
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadAsync(
        Guid userId,
        string role,
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var file = await storedFiles.QueryNoTracking()
            .FirstOrDefaultAsync(f => f.Id == fileId, cancellationToken)
            ?? throw new NotFoundException("El archivo no existe.");

        var canAccess = file.OwnerUserId == userId;

        if (!canAccess && role == RoleNames.Empleador)
        {
            canAccess = await connections.QueryNoTracking()
                .AnyAsync(c => c.EmployerId == userId && c.StudentId == file.OwnerUserId, cancellationToken);
        }

        if (!canAccess && role == RoleNames.Administrador)
        {
            canAccess = true;
        }

        if (!canAccess)
            throw new NotFoundException("El archivo no existe.");

        var stream = await storage.OpenReadAsync(file.ObjectKey, cancellationToken);
        return (stream, file.ContentType, file.OriginalName);
    }

    private static async Task<bool> MatchesSignatureAsync(
        Stream stream,
        string contentType,
        CancellationToken cancellationToken)
    {
        if (stream.CanSeek) stream.Position = 0;

        var header = new byte[8];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        if (stream.CanSeek) stream.Position = 0;

        if (read < 4) return false;

        return contentType switch
        {
            "application/pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            "image/jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            _ => false,
        };
    }

    private static string GuessContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };

    private static ValidationAppException FieldError(string field, string message)
        => new(message, new Dictionary<string, string[]> { [field] = [message] });
}
