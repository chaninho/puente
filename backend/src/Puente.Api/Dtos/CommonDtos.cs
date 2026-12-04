using Puente.Api.Data.Entities;

namespace Puente.Api.Dtos;

public sealed record FileDto(
    Guid Id,
    FileKind Kind,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    DateTime CreatedAt);

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    string? Link,
    bool IsRead,
    DateTime CreatedAt);

public sealed record NotificationsResponse(
    IReadOnlyList<NotificationDto> Items,
    int UnreadCount);
