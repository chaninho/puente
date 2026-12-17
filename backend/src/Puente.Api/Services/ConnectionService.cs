using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IConnectionService
{
    Task<ConnectionDetailDto> AcceptProposalAsync(Guid studentId, Guid proposalId, CancellationToken cancellationToken = default);
    Task<PagedResult<ConnectionListItemDto>> GetMineAsync(Guid userId, string role, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ConnectionDetailDto> GetDetailAsync(Guid userId, string role, Guid connectionId, CancellationToken cancellationToken = default);
    Task<ConnectionDetailDto> SetContactedAsync(Guid studentId, Guid connectionId, bool contacted, CancellationToken cancellationToken = default);
    Task<ConnectionDetailDto> SetAgreementAsync(Guid employerId, Guid connectionId, bool agreement, CancellationToken cancellationToken = default);
    Task<ConnectionDetailDto> RateAsync(Guid userId, string role, Guid connectionId, RatingRequest request, CancellationToken cancellationToken = default);
    Task ProcessDeadlinesAsync(CancellationToken cancellationToken = default);
}

public sealed class ConnectionService(
    IRepository<Connection> connections,
    IRepository<Proposal> proposals,
    IRepository<Rating> ratings,
    IRepository<AssignedTag> assignedTags,
    IRepository<Tag> tags,
    IProfileService profiles,
    IReputationService reputation,
    INotificationService notifications,
    IGateService gate,
    IQuotaService quota,
    IConfigurationService configuration,
    IUnitOfWork unitOfWork,
    ILogger<ConnectionService> logger) : IConnectionService
{
    public async Task<ConnectionDetailDto> AcceptProposalAsync(
        Guid studentId,
        Guid proposalId,
        CancellationToken cancellationToken = default)
    {
        await gate.EnsureCanAcceptAsync(studentId, cancellationToken);

        var proposal = await proposals.Query()
            .Include(p => p.Offer)
            .FirstOrDefaultAsync(p => p.Id == proposalId, cancellationToken)
            ?? throw new NotFoundException("La propuesta no existe.");

        if (proposal.StudentId != studentId)
            throw new NotFoundException("La propuesta no existe.");

        if (proposal.Status != ProposalStatus.Pendiente)
            throw new ConflictException("La propuesta ya fue respondida.");

        // Hook de cupos: con el prototipo deshabilitado el servicio es un no-op.
        await quota.EnsureCanConsumeAsync(proposal.StudentId, cancellationToken);

        var now = DateTime.UtcNow;
        var connection = new Connection
        {
            ProposalId = proposal.Id,
            StudentId = proposal.StudentId,
            EmployerId = proposal.EmployerId,
            OfferId = proposal.OfferId,
            Modality = proposal.Origin == ProposalOrigin.Postulacion
                ? ConnectionModality.Oferta
                : ConnectionModality.SeleccionDirecta,
            Status = ConnectionStatus.EnCurso,
            AcceptedAt = now,
        };

        proposal.Status = ProposalStatus.Aceptada;
        proposal.RespondedAt = now;

        await connections.AddAsync(connection, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("La propuesta ya fue aceptada.");
        }

        await quota.ConsumeAsync(proposal.StudentId, connection.Id, cancellationToken);

        await notifications.CreateAsync(
            proposal.EmployerId,
            NotificationType.ConexionCreada,
            "Conexión aceptada",
            proposal.Offer is null
                ? "El estudiante aceptó tu propuesta de contacto. Ya puedes ver sus datos."
                : $"El estudiante aceptó tu propuesta para \"{proposal.Offer.Title}\". Ya puedes ver sus datos.",
            $"/conexiones/{connection.Id}",
            cancellationToken);

        logger.LogInformation("Conexión {ConnectionId} creada para propuesta {ProposalId}", connection.Id, proposal.Id);
        return await GetDetailAsync(studentId, RoleNames.Estudiante, connection.Id, cancellationToken);
    }

    public async Task<PagedResult<ConnectionListItemDto>> GetMineAsync(
        Guid userId,
        string role,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await ProcessDeadlinesAsync(cancellationToken);

        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(
            pageSize <= 0 ? PaginationDefaults.PageSize : pageSize,
            1,
            PaginationDefaults.MaxPageSize);

        var query = connections.QueryNoTracking();
        query = role switch
        {
            RoleNames.Estudiante => query.Where(c => c.StudentId == userId),
            RoleNames.Empleador => query.Where(c => c.EmployerId == userId),
            _ => query.Where(c => false),
        };

        var total = await query.CountAsync(cancellationToken);

        var pageIds = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var pageConnections = await DetailedQuery()
            .Where(c => pageIds.Contains(c.Id))
            .ToListAsync(cancellationToken);

        var ordered = pageIds
            .Select(id => pageConnections.FirstOrDefault(c => c.Id == id))
            .Where(c => c is not null)
            .Cast<Connection>()
            .ToList();

        var studentIds = ordered.Select(c => c.StudentId).Distinct().ToList();
        var employerIds = ordered.Select(c => c.EmployerId).Distinct().ToList();
        var studentReps = await reputation.GetReputationsAsync(studentIds, cancellationToken);
        var employerReps = await reputation.GetReputationsAsync(employerIds, cancellationToken);

        var counterpartIds = ordered
            .Select(c => role == RoleNames.Estudiante ? c.EmployerId : c.StudentId)
            .Distinct()
            .ToList();

        var myTags = await assignedTags.QueryNoTracking()
            .Include(a => a.Tag)
            .Where(a => a.EvaluatorId == userId && counterpartIds.Contains(a.EvaluatedId))
            .ToDictionaryAsync(a => a.EvaluatedId, cancellationToken);

        var gateStatus = await gate.GetStatusAsync(userId, role, cancellationToken);
        var gateDays = await configuration.GetIntAsync(ConfigKeys.GateDiasEspera, 7, cancellationToken);
        var sinRespuestaDias = await configuration.GetIntAsync(ConfigKeys.SinRespuestaDias, 7, cancellationToken);
        var windowDays = await configuration.GetIntAsync(ConfigKeys.CalificacionVentanaDias, 7, cancellationToken);
        var now = DateTime.UtcNow;

        var items = ordered.Select(c =>
        {
            var isStudent = role == RoleNames.Estudiante;
            var counterpartId = isStudent ? c.EmployerId : c.StudentId;
            myTags.TryGetValue(counterpartId, out var myTag);
            var myRating = BuildMyRating(c, userId, myTag);
            var bothRated = c.Ratings.Select(r => r.EvaluatorId).Distinct().Count() >= 2;

            return new ConnectionListItemDto(
                c.Id,
                c.Status,
                c.Modality,
                c.OfferId,
                c.Offer?.Title,
                Mappers.ToPublic(
                    c.Student,
                    studentReps.GetValueOrDefault(c.StudentId, ReputationDto.Empty),
                    photoFileId: c.Student.PhotoFileId),
                Mappers.ToMinimal(c.Employer, employerReps.GetValueOrDefault(c.EmployerId, ReputationDto.Empty)),
                c.CreatedAt,
                c.AcceptedAt,
                c.RatingAvailableAt,
                bothRated,
                myRating,
                isStudent ? Mappers.DisplayName(c.Employer) : c.Student.User.FullName,
                isStudent ? Initials(Mappers.DisplayName(c.Employer)) : Initials(c.Student.User.FullName),
                ComputeDeadline(c, now, gateDays, sinRespuestaDias, windowDays),
                DescribeEvent(c, now, sinRespuestaDias));
        }).ToList();

        _ = gateStatus;
        return new PagedResult<ConnectionListItemDto>(items, normalizedPage, normalizedSize, total);
    }

    public async Task<ConnectionDetailDto> GetDetailAsync(
        Guid userId,
        string role,
        Guid connectionId,
        CancellationToken cancellationToken = default)
    {
        await ProcessDeadlinesAsync(cancellationToken);

        var connection = await DetailedQuery()
            .Include(c => c.Ratings)
            .FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new NotFoundException("La conexión no existe.");

        var isStudent = role == RoleNames.Estudiante;
        var isEmployer = role == RoleNames.Empleador;

        if ((isStudent && connection.StudentId != userId) || (isEmployer && connection.EmployerId != userId)
            || (!isStudent && !isEmployer))
        {
            throw new NotFoundException("La conexión no existe.");
        }

        var counterpartId = isStudent ? connection.EmployerId : connection.StudentId;
        var now = DateTime.UtcNow;

        var myTag = await assignedTags.QueryNoTracking()
            .Include(a => a.Tag)
            .FirstOrDefaultAsync(a => a.EvaluatorId == userId && a.EvaluatedId == counterpartId, cancellationToken);

        var counterpartTag = await assignedTags.QueryNoTracking()
            .Include(a => a.Tag)
            .FirstOrDefaultAsync(a => a.EvaluatorId == counterpartId && a.EvaluatedId == userId, cancellationToken);

        var studentRep = await reputation.GetReputationAsync(connection.StudentId, cancellationToken);
        var employerRep = await reputation.GetReputationAsync(connection.EmployerId, cancellationToken);

        var gateStatus = await gate.GetStatusAsync(userId, role, cancellationToken);
        var windowDays = await configuration.GetIntAsync(ConfigKeys.CalificacionVentanaDias, 7, cancellationToken);
        var sinRespuestaDias = await configuration.GetIntAsync(ConfigKeys.SinRespuestaDias, 7, cancellationToken);
        var contactResponseAvailableAt = ConnectionTiming.GetContactResponseAvailableAt(connection, sinRespuestaDias);

        var myRating = BuildMyRating(connection, userId, myTag);
        var canSeeCounterpart = connection.Ratings.Select(r => r.EvaluatorId).Distinct().Count() >= 2
                                || (connection.RatingAvailableAt is { } available
                                    && available.AddDays(windowDays) <= now
                                    && connection.EmployerAgreement == true);

        MyRatingDto? counterpartRating = null;
        if (canSeeCounterpart)
        {
            var otherRating = connection.Ratings.FirstOrDefault(r => r.EvaluatorId == counterpartId);
            if (otherRating is not null || counterpartTag is not null)
            {
                counterpartRating = new MyRatingDto(
                    otherRating?.Score,
                    counterpartTag?.TagId,
                    counterpartTag?.Tag.Text,
                    counterpartTag?.Tag.Type,
                    otherRating?.UpdatedAt ?? counterpartTag?.UpdatedAt);
            }
        }

        var studentContact = await profiles.GetStudentPrivateContactAsync(connection.StudentId, cancellationToken);

        var permissions = new ConnectionPermissionsDto(
            isStudent && connection.Status == ConnectionStatus.EnCurso && connection.StudentContacted is null
                       && contactResponseAvailableAt <= now,
            isEmployer && connection.Status == ConnectionStatus.EnCurso
                       && connection.StudentContacted == true
                       && connection.EmployerAgreement is null,
            CanRate(connection, isStudent, now, windowDays),
            isStudent && gateStatus.CanAcceptConnections,
            isEmployer && gateStatus.CanPublishOffers,
            gateStatus.Message);

        var gateDays = await configuration.GetIntAsync(ConfigKeys.GateDiasEspera, 7, cancellationToken);

        return new ConnectionDetailDto(
            connection.Id,
            connection.Status,
            connection.Modality,
            connection.OfferId,
            connection.Offer?.Title,
            connection.Proposal?.EstimatedContactTime,
            Mappers.ToPublic(connection.Student, studentRep),
            Mappers.ToMinimal(connection.Employer, employerRep),
            connection.CreatedAt,
            connection.AcceptedAt,
            contactResponseAvailableAt,
            connection.StudentContacted,
            connection.StudentRespondedAt,
            connection.EmployerAgreement,
            connection.EmployerRespondedAt,
            connection.RatingAvailableAt,
            connection.FinishedAt,
            connection.CloseReason,
            ComputeDeadline(connection, now, gateDays, sinRespuestaDias, windowDays),
            studentContact,
            myRating,
            counterpartRating,
            permissions);
    }

    public async Task<ConnectionDetailDto> SetContactedAsync(
        Guid studentId,
        Guid connectionId,
        bool contacted,
        CancellationToken cancellationToken = default)
    {
        var connection = await connections.Query()
            .Include(c => c.Offer)
            .Include(c => c.Proposal)
            .FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new NotFoundException("La conexión no existe.");

        if (connection.StudentId != studentId)
            throw new NotFoundException("La conexión no existe.");

        if (connection.Status != ConnectionStatus.EnCurso)
            throw new ConflictException("La conexión ya no está en curso.");

        if (connection.StudentContacted is not null)
            throw new ConflictException("Ya respondiste si fuiste contactado.");

        var now = DateTime.UtcNow;
        var sinRespuestaDias = await configuration.GetIntAsync(ConfigKeys.SinRespuestaDias, 7, cancellationToken);
        var contactResponseAvailableAt = ConnectionTiming.GetContactResponseAvailableAt(connection, sinRespuestaDias);

        if (now < contactResponseAvailableAt)
        {
            throw new ConflictException(
                $"Aún no puedes confirmar si fuiste contactado. Podrás responder a partir del {contactResponseAvailableAt.ToLocalTime():dd-MM-yyyy} según el plazo de contacto acordado.");
        }
        connection.StudentContacted = contacted;
        connection.StudentRespondedAt = now;

        if (!contacted)
        {
            connection.Status = ConnectionStatus.Finalizado;
            connection.FinishedAt = now;
            connection.CloseReason = "no_contacto";
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.CreateAsync(
            connection.EmployerId,
            contacted ? NotificationType.AcuerdoPendiente : NotificationType.ContactoPendiente,
            contacted ? "El estudiante confirma contacto" : "El estudiante no fue contactado",
            contacted
                ? "El estudiante indicó que fue contactado. Confirma si hubo acuerdo."
                : "El estudiante indicó que no fue contactado. La conexión quedó concretada.",
            $"/conexiones/{connection.Id}",
            cancellationToken);

        return await GetDetailAsync(studentId, RoleNames.Estudiante, connection.Id, cancellationToken);
    }

    public async Task<ConnectionDetailDto> SetAgreementAsync(
        Guid employerId,
        Guid connectionId,
        bool agreement,
        CancellationToken cancellationToken = default)
    {
        var connection = await connections.Query()
            .Include(c => c.Offer)
            .FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new NotFoundException("La conexión no existe.");

        if (connection.EmployerId != employerId)
            throw new NotFoundException("La conexión no existe.");

        if (connection.Status != ConnectionStatus.EnCurso)
            throw new ConflictException("La conexión ya no está en curso.");

        if (connection.StudentContacted != true)
            throw new ConflictException("El estudiante aún no confirma que fue contactado.");

        if (connection.EmployerAgreement is not null)
            throw new ConflictException("Ya confirmaste si hubo acuerdo.");

        var now = DateTime.UtcNow;
        connection.EmployerAgreement = agreement;
        connection.EmployerRespondedAt = now;

        if (!agreement)
        {
            connection.Status = ConnectionStatus.Finalizado;
            connection.FinishedAt = now;
            connection.CloseReason = "sin_acuerdo";
        }
        else
        {
            var esperaDias = await configuration.GetIntAsync(ConfigKeys.CalificacionEsperaDias, 7, cancellationToken);
            connection.RatingAvailableAt = ComputeRatingAvailableAt(connection, now, esperaDias);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.CreateAsync(
            connection.StudentId,
            agreement ? NotificationType.CalificacionDisponible : NotificationType.AcuerdoPendiente,
            agreement ? "Acuerdo confirmado" : "Sin acuerdo",
            agreement
                ? connection.RatingAvailableAt is { } ratingAt && ratingAt <= now
                    ? "El empleador confirmó el acuerdo. Ya puedes calificarlo."
                    : $"El empleador confirmó el acuerdo. Podrás calificarlo desde el {connection.RatingAvailableAt?.ToLocalTime():dd-MM-yyyy}."
                : "El empleador indicó que no hubo acuerdo. La conexión quedó concretada.",
            $"/conexiones/{connection.Id}",
            cancellationToken);

        return await GetDetailAsync(employerId, RoleNames.Empleador, connection.Id, cancellationToken);
    }

    public async Task<ConnectionDetailDto> RateAsync(
        Guid userId,
        string role,
        Guid connectionId,
        RatingRequest request,
        CancellationToken cancellationToken = default)
    {
        var connection = await connections.Query()
            .Include(c => c.Offer)
            .Include(c => c.Ratings)
            .FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new NotFoundException("La conexión no existe.");

        var isStudent = role == RoleNames.Estudiante;
        var isEmployer = role == RoleNames.Empleador;

        if ((isStudent && connection.StudentId != userId) || (isEmployer && connection.EmployerId != userId))
            throw new NotFoundException("La conexión no existe.");

        var now = DateTime.UtcNow;
        var windowDays = await configuration.GetIntAsync(ConfigKeys.CalificacionVentanaDias, 7, cancellationToken);

        if (!CanRate(connection, isStudent, now, windowDays))
        {
            var expired = connection.EmployerAgreement == true
                          && connection.RatingAvailableAt is { } available
                          && now >= available.AddDays(Math.Max(1, windowDays));
            throw new ConflictException(expired
                ? "El plazo para calificar esta conexión ya venció."
                : "La calificación aún no está disponible para esta conexión.");
        }

        var noContact = connection.StudentContacted == false;

        if (noContact && !isStudent)
            throw new ForbiddenException("Solo el estudiante puede registrar la etiqueta en este caso.");

        if (request.TagId is null)
            throw FieldError("TagId", "Selecciona una etiqueta.");

        var evaluatedId = isStudent ? connection.EmployerId : connection.StudentId;
        var targetRole = isStudent ? TagTargetRole.Empleador : TagTargetRole.Estudiante;

        var tag = await tags.QueryNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TagId && t.IsActive, cancellationToken)
            ?? throw FieldError("TagId", "La etiqueta seleccionada no es válida.");

        if (tag.TargetRole != targetRole)
            throw FieldError("TagId", "La etiqueta no corresponde al rol evaluado.");

        int? score = request.Score;
        if (noContact)
        {
            if (score is not null)
                throw FieldError("Score", "En este caso solo puedes asignar una etiqueta, sin puntaje.");
        }
        else
        {
            if (score is null)
                throw FieldError("Score", "Asigna una puntuación de 1 a 5.");
            if (score is < 1 or > 5)
                throw FieldError("Score", "La puntuación debe estar entre 1 y 5.");
        }

        var rating = connection.Ratings.FirstOrDefault(r => r.EvaluatorId == userId);
        var isNewRating = rating is null;

        if (rating is null)
        {
            rating = new Rating
            {
                ConnectionId = connection.Id,
                EvaluatorId = userId,
                EvaluatedId = evaluatedId,
                EvaluatorRole = targetRole,
                Score = score,
            };
            await ratings.AddAsync(rating, cancellationToken);
        }
        else
        {
            rating.Score = score;
            rating.EvaluatedId = evaluatedId;
            rating.EvaluatorRole = targetRole;
            rating.UpdatedAt = now;
        }

        var assignedTag = await assignedTags.Query()
            .FirstOrDefaultAsync(a => a.EvaluatorId == userId && a.EvaluatedId == evaluatedId, cancellationToken);

        if (assignedTag is null)
        {
            await assignedTags.AddAsync(new AssignedTag
            {
                EvaluatorId = userId,
                EvaluatedId = evaluatedId,
                TagId = tag.Id,
                SourceConnectionId = connection.Id,
            }, cancellationToken);
        }
        else
        {
            assignedTag.TagId = tag.Id;
            assignedTag.SourceConnectionId = connection.Id;
            assignedTag.UpdatedAt = now;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (!noContact)
        {
            var ratedCount = await ratings.QueryNoTracking()
                .CountAsync(r => r.ConnectionId == connection.Id, cancellationToken);

            if (ratedCount >= 2 && connection.Status == ConnectionStatus.EnCurso)
            {
                connection.Status = ConnectionStatus.Finalizado;
                connection.FinishedAt = now;
                connection.CloseReason = "finalizado";
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        if (isNewRating)
        {
            await notifications.CreateAsync(
                evaluatedId,
                NotificationType.CalificacionDisponible,
                "Recibiste una evaluación",
                "Tu contraparte registró una evaluación sobre la conexión.",
                $"/reputacion/{evaluatedId}",
                cancellationToken);
        }

        await reputation.ApplyPenaltiesAsync(evaluatedId, cancellationToken);

        return await GetDetailAsync(userId, role, connection.Id, cancellationToken);
    }

    public async Task ProcessDeadlinesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sinRespuestaDias = await configuration.GetIntAsync(ConfigKeys.SinRespuestaDias, 7, cancellationToken);
        var windowDays = await configuration.GetIntAsync(ConfigKeys.CalificacionVentanaDias, 7, cancellationToken);

        var candidates = await connections.Query()
            .Include(c => c.Proposal)
            .Include(c => c.Offer)
            .Where(c => c.Status == ConnectionStatus.EnCurso)
            .ToListAsync(cancellationToken);

        var changed = new List<Connection>();

        foreach (var connection in candidates)
        {
            if (connection.StudentContacted is null
                && ConnectionTiming.GetContactResponseCloseAt(connection, sinRespuestaDias) <= now)
            {
                connection.Status = ConnectionStatus.SinRespuesta;
                connection.FinishedAt = now;
                connection.CloseReason = "sin_respuesta_estudiante";
                changed.Add(connection);
                continue;
            }

            if (connection.StudentContacted == true
                && connection.EmployerAgreement is null
                && connection.StudentRespondedAt is { } studentResponded
                && studentResponded.AddDays(sinRespuestaDias) <= now)
            {
                connection.Status = ConnectionStatus.SinRespuesta;
                connection.FinishedAt = now;
                connection.CloseReason = "sin_respuesta_empleador";
                changed.Add(connection);
                continue;
            }

            if (connection.EmployerAgreement == true
                && connection.RatingAvailableAt is { } ratingAt
                && ratingAt.AddDays(windowDays) <= now)
            {
                connection.Status = ConnectionStatus.Finalizado;
                connection.FinishedAt = now;
                connection.CloseReason = "plazo_calificacion";
                changed.Add(connection);
            }
        }

        if (changed.Count == 0) return;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var connection in changed)
        {
            await notifications.CreateAsync(
                connection.StudentId,
                NotificationType.AcuerdoPendiente,
                "Conexión cerrada",
                connection.CloseReason == "plazo_calificacion"
                    ? "La conexión se cerró al cumplirse el plazo de calificación."
                    : "La conexión se cerró sin respuesta.",
                $"/conexiones/{connection.Id}",
                cancellationToken);
        }

        logger.LogInformation("Se procesaron {Count} conexiones vencidas", changed.Count);
    }

    private IQueryable<Connection> DetailedQuery() => connections.QueryNoTracking()
        .Include(c => c.Offer)
        .Include(c => c.Proposal)
        .Include(c => c.Student).ThenInclude(s => s.User)
        .Include(c => c.Student).ThenInclude(s => s.Institution)
        .Include(c => c.Student).ThenInclude(s => s.Career)
        .Include(c => c.Student).ThenInclude(s => s.Commune)
        .Include(c => c.Student).ThenInclude(s => s.Categories).ThenInclude(category => category.Category)
        .Include(c => c.Student).ThenInclude(s => s.Languages).ThenInclude(l => l.Language)
        .Include(c => c.Student).ThenInclude(s => s.Availabilities)
        .Include(c => c.Employer).ThenInclude(e => e.User)
        .Include(c => c.Employer).ThenInclude(e => e.Commune)
        .AsSplitQuery();

    private static bool CanRate(Connection connection, bool isStudent, DateTime now, int windowDays)
    {
        if (isStudent && connection.StudentContacted == false) return true;
        return connection.EmployerAgreement == true
               && connection.RatingAvailableAt is { } available
               && available <= now
               && now < available.AddDays(Math.Max(1, windowDays));
    }

    private static DateTime? ComputeRatingAvailableAt(Connection connection, DateTime now, int esperaDias)
    {
        if (connection.Offer is null) return now.AddDays(Math.Max(1, esperaDias));

        if (connection.Offer.Type == OfferType.Puntual && connection.Offer.EndDate is { } end)
        {
            var deadline = end.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            return deadline <= now ? now : deadline;
        }

        if (connection.Offer.IsIndefinite || connection.Offer.EndDate is null)
            return now.AddDays(Math.Max(1, esperaDias));

        var fixedEnd = connection.Offer.EndDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        return fixedEnd <= now ? now : fixedEnd;
    }

    private static MyRatingDto? BuildMyRating(Connection connection, Guid userId, AssignedTag? tag)
    {
        var rating = connection.Ratings.FirstOrDefault(r => r.EvaluatorId == userId);
        if (rating is null && tag is null) return null;

        return new MyRatingDto(
            rating?.Score,
            tag?.TagId,
            tag?.Tag?.Text,
            tag?.Tag?.Type,
            rating?.UpdatedAt ?? tag?.UpdatedAt);
    }

    private static DateTime? ComputeDeadline(
        Connection connection,
        DateTime now,
        int gateDays,
        int sinRespuestaDias,
        int windowDays)
    {
        if (connection.Status != ConnectionStatus.EnCurso) return null;

        if (connection.StudentContacted is null)
        {
            var availableAt = ConnectionTiming.GetContactResponseAvailableAt(connection, sinRespuestaDias);
            return availableAt.AddDays(Math.Max(1, gateDays));
        }

        if (connection.EmployerAgreement is null)
            return (connection.StudentRespondedAt ?? connection.AcceptedAt).AddDays(gateDays);

        if (connection.RatingAvailableAt is { } ratingAt)
            return ratingAt > now ? ratingAt : ratingAt.AddDays(windowDays);

        return null;
    }

    private static string? DescribeEvent(Connection connection, DateTime now, int sinRespuestaDias) =>
        connection.Status switch
        {
            ConnectionStatus.SinRespuesta => null,
            ConnectionStatus.Finalizado => connection.CloseReason switch
            {
                "no_contacto" => "No fue contactado",
                "sin_acuerdo" => "Sin acuerdo",
                "plazo_calificacion" => "Plazo de calificación cumplido",
                _ => null,
            },
            _ when connection.StudentContacted is null
                && now < ConnectionTiming.GetContactResponseAvailableAt(connection, sinRespuestaDias)
                => "Plazo de contacto en curso",
            _ when connection.StudentContacted is null => "Esperando respuesta del estudiante",
            _ when connection.EmployerAgreement is null => "Esperando confirmación del empleador",
            _ => "Acuerdo confirmado",
        };

    private static string Initials(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "?";
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
        return $"{parts[0][..1]}{parts[^1][..1]}".ToUpperInvariant();
    }

    private static ValidationAppException FieldError(string field, string message)
        => new(message, new Dictionary<string, string[]> { [field] = [message] });
}
