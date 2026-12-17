using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IApplicationService
{
    Task<ApplicationSummaryDto> ApplyAsync(Guid studentId, Guid offerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApplicationDto>> GetForOfferAsync(Guid employerId, Guid offerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApplicationSummaryDto>> GetMineAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<ApplicationSelectionResultDto> SelectAsync(Guid employerId, Guid applicationId, CancellationToken cancellationToken = default);
    Task<ApplicationSummaryDto> RejectAsync(Guid employerId, Guid applicationId, CancellationToken cancellationToken = default);
}

public sealed class ApplicationService(
    IRepository<OfferApplication> applications,
    IRepository<Offer> offers,
    IRepository<Proposal> proposals,
    IRepository<Connection> connections,
    IRepository<StudentProfile> students,
    IReputationService reputation,
    IGateService gate,
    IQuotaService quota,
    INotificationService notifications,
    IUnitOfWork unitOfWork) : IApplicationService
{
    public async Task<ApplicationSummaryDto> ApplyAsync(
        Guid studentId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var studentExists = await students.QueryNoTracking()
            .AnyAsync(s => s.UserId == studentId, cancellationToken);
        if (!studentExists) throw new ForbiddenException("Solo un estudiante puede postular a ofertas.");

        var offer = await offers.QueryNoTracking()
            .FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException("La oferta no existe.");

        if (offer.Status != OfferStatus.Abierta)
            throw new ConflictException("La oferta ya está cerrada.");

        var alreadySelected = await applications.QueryNoTracking()
            .AnyAsync(a => a.OfferId == offerId && a.Status == ApplicationStatus.Aceptada, cancellationToken);

        if (alreadySelected)
            throw new ConflictException("Esta oferta ya tiene un estudiante seleccionado.");

        var alreadyApplied = await applications.QueryNoTracking()
            .AnyAsync(a => a.OfferId == offerId && a.StudentId == studentId, cancellationToken);

        if (alreadyApplied)
            throw new ConflictException("Ya postulaste a esta oferta.");

        var application = new OfferApplication
        {
            OfferId = offerId,
            StudentId = studentId,
            Status = ApplicationStatus.Pendiente,
        };

        await applications.AddAsync(application, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var pendingCount = await applications.QueryNoTracking()
            .CountAsync(a => a.OfferId == offerId && a.Status == ApplicationStatus.Pendiente, cancellationToken);

        await notifications.NotifyNewApplicationAsync(
            offer.EmployerId,
            offer.Id,
            offer.Title,
            pendingCount,
            cancellationToken);

        return new ApplicationSummaryDto(
            application.Id,
            offer.Id,
            offer.Title,
            offer.Status,
            application.Status,
            application.CreatedAt,
            null);
    }

    public async Task<IReadOnlyList<ApplicationDto>> GetForOfferAsync(
        Guid employerId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var offer = await offers.QueryNoTracking()
            .FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException("La oferta no existe.");

        if (offer.EmployerId != employerId) throw new NotFoundException("La oferta no existe.");

        var list = await applications.QueryNoTracking()
            .Include(a => a.Student).ThenInclude(s => s.User)
            .Include(a => a.Student).ThenInclude(s => s.Institution)
            .Include(a => a.Student).ThenInclude(s => s.Career)
            .Include(a => a.Student).ThenInclude(s => s.Commune)
            .Include(a => a.Student).ThenInclude(s => s.Categories).ThenInclude(c => c.Category)
            .Include(a => a.Student).ThenInclude(s => s.Languages).ThenInclude(l => l.Language)
            .Include(a => a.Student).ThenInclude(s => s.Availabilities)
            .Include(a => a.Proposal)
            .Where(a => a.OfferId == offerId)
            .OrderBy(a => a.CreatedAt)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var studentIds = list.Select(a => a.StudentId).Distinct().ToList();
        var reps = await reputation.GetReputationsAsync(studentIds, cancellationToken);

        var connectedStudentIds = await connections.QueryNoTracking()
            .Where(c => c.EmployerId == employerId && studentIds.Contains(c.StudentId))
            .Select(c => c.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var connectedStudents = connectedStudentIds.ToHashSet();

        return list.Select(a => new ApplicationDto(
            a.Id,
            a.OfferId,
            offer.Title,
            Mappers.ToPublic(
                a.Student,
                reps.GetValueOrDefault(a.StudentId, ReputationDto.Empty),
                photoFileId: connectedStudents.Contains(a.StudentId) ? a.Student.PhotoFileId : null),
            a.Status,
            a.CreatedAt,
            a.ProposalId)).ToList();
    }

    public async Task<IReadOnlyList<ApplicationSummaryDto>> GetMineAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        return await applications.QueryNoTracking()
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new ApplicationSummaryDto(
                a.Id,
                a.OfferId,
                a.Offer.Title,
                a.Offer.Status,
                a.Status,
                a.CreatedAt,
                a.ProposalId))
            .ToListAsync(cancellationToken);
    }

    public async Task<ApplicationSelectionResultDto> SelectAsync(
        Guid employerId,
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        var application = await applications.Query()
            .Include(a => a.Offer)
            .Include(a => a.Proposal)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new NotFoundException("La postulación no existe.");

        if (application.Offer.EmployerId != employerId)
            throw new NotFoundException("La postulación no existe.");

        if (application.Proposal is not null)
            throw new ConflictException("Esta postulación ya fue seleccionada.");

        if (application.Status != ApplicationStatus.Pendiente)
            throw new ConflictException("La postulación ya no está pendiente.");

        var offerAlreadySelected = await applications.QueryNoTracking()
            .AnyAsync(a => a.OfferId == application.OfferId
                           && a.Id != application.Id
                           && a.Status == ApplicationStatus.Aceptada, cancellationToken);

        if (offerAlreadySelected)
            throw new ConflictException("Esta oferta ya tiene un estudiante seleccionado.");

        var now = DateTime.UtcNow;
        var otherPending = await applications.Query()
            .Where(a => a.OfferId == application.OfferId
                        && a.Id != application.Id
                        && a.Status == ApplicationStatus.Pendiente)
            .ToListAsync(cancellationToken);

        await gate.EnsureCanAcceptAsync(application.StudentId, cancellationToken);
        await quota.EnsureCanConsumeAsync(application.StudentId, cancellationToken);

        var proposal = new Proposal
        {
            OfferId = application.OfferId,
            StudentId = application.StudentId,
            EmployerId = employerId,
            Origin = ProposalOrigin.Postulacion,
            Status = ProposalStatus.Aceptada,
            CreatedAt = now,
            RespondedAt = now,
        };

        var connection = new Connection
        {
            ProposalId = proposal.Id,
            StudentId = application.StudentId,
            EmployerId = employerId,
            OfferId = application.OfferId,
            Modality = ConnectionModality.Oferta,
            Status = ConnectionStatus.EnCurso,
            CreatedAt = now,
            AcceptedAt = now,
        };

        application.Status = ApplicationStatus.Aceptada;
        application.UpdatedAt = now;
        application.ProposalId = proposal.Id;
        application.Offer.Status = OfferStatus.Cerrada;
        application.Offer.UpdatedAt = now;

        foreach (var other in otherPending)
        {
            other.Status = ApplicationStatus.Rechazada;
            other.UpdatedAt = now;
        }

        await proposals.AddAsync(proposal, cancellationToken);
        await connections.AddAsync(connection, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await quota.ConsumeAsync(application.StudentId, connection.Id, cancellationToken);

        foreach (var other in otherPending)
        {
            await notifications.CreateAsync(
                other.StudentId,
                NotificationType.PropuestaRechazada,
                "Postulación rechazada",
                $"Tu postulación a \"{application.Offer.Title}\" fue rechazada porque la oferta ya tiene un estudiante seleccionado.",
                "/postulaciones",
                cancellationToken);
        }

        await notifications.CreateAsync(
            application.StudentId,
            NotificationType.PropuestaAceptada,
            "Fuiste seleccionado",
            $"El empleador aceptó tu postulación para \"{application.Offer.Title}\". La conexión ya está activa.",
            $"/conexiones/{connection.Id}",
            cancellationToken);

        return new ApplicationSelectionResultDto(connection.Id, application.OfferId);
    }

    public async Task<ApplicationSummaryDto> RejectAsync(
        Guid employerId,
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        var application = await applications.Query()
            .Include(a => a.Offer)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new NotFoundException("La postulación no existe.");

        if (application.Offer.EmployerId != employerId)
            throw new NotFoundException("La postulación no existe.");

        if (application.Status != ApplicationStatus.Pendiente)
            throw new ConflictException("La postulación ya no está pendiente.");

        application.Status = ApplicationStatus.Rechazada;
        application.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.CreateAsync(
            application.StudentId,
            NotificationType.PropuestaRechazada,
            "Postulación rechazada",
            $"Tu postulación a \"{application.Offer.Title}\" fue rechazada.",
            "/postulaciones",
            cancellationToken);

        return new ApplicationSummaryDto(
            application.Id,
            application.OfferId,
            application.Offer.Title,
            application.Offer.Status,
            application.Status,
            application.CreatedAt,
            application.ProposalId);
    }

}
