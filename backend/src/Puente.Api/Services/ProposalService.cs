using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IProposalService
{
    Task<ProposalDto> ExpressInterestAsync(
        Guid employerId,
        Guid studentId,
        InterestRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProposalDto>> GetMineAsync(
        Guid userId,
        string role,
        CancellationToken cancellationToken = default);

    Task RejectAsync(Guid studentId, Guid proposalId, CancellationToken cancellationToken = default);
}

public sealed class ProposalService(
    IRepository<Proposal> proposals,
    IRepository<OfferApplication> applications,
    IRepository<Offer> offers,
    IRepository<StudentProfile> students,
    IRepository<EmployerProfile> employers,
    IReputationService reputation,
    INotificationService notifications,
    IUnitOfWork unitOfWork) : IProposalService
{
    public async Task<ProposalDto> ExpressInterestAsync(
        Guid employerId,
        Guid studentId,
        InterestRequest request,
        CancellationToken cancellationToken = default)
    {
        var employer = await LoadEmployerAsync(employerId, cancellationToken);
        var student = await LoadStudentAsync(studentId, cancellationToken);

        if (student.User.Status == AccountStatus.Bloqueada)
            throw new ConflictException("No puedes contactar a este estudiante.");

        Offer? offer = null;
        if (request.OfferId is { } offerId)
        {
            offer = await offers.QueryNoTracking()
                .FirstOrDefaultAsync(o => o.Id == offerId && o.EmployerId == employerId, cancellationToken)
                ?? throw new NotFoundException("La oferta no existe.");

            if (offer.Status != OfferStatus.Abierta)
                throw new ConflictException("La oferta ya está cerrada.");
        }

        var proposal = new Proposal
        {
            OfferId = offer?.Id,
            StudentId = studentId,
            EmployerId = employerId,
            Origin = ProposalOrigin.InteresDirecto,
            Status = ProposalStatus.Pendiente,
            EstimatedContactTime = request.EstimatedContactTime?.Trim(),
        };

        await proposals.AddAsync(proposal, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.CreateAsync(
            studentId,
            NotificationType.PropuestaRecibida,
            "Un empleador está interesado en tu perfil",
            offer is null
                ? $"{Mappers.DisplayName(employer)} quiere contactarte."
                : $"{Mappers.DisplayName(employer)} quiere contactarte para \"{offer.Title}\".",
            "/conexiones?tab=Pendiente",
            cancellationToken);

        var studentRep = await reputation.GetReputationAsync(studentId, cancellationToken);
        var employerRep = await reputation.GetReputationAsync(employerId, cancellationToken);
        proposal.Student = student;
        proposal.Employer = employer;
        proposal.Offer = offer;

        return ProposalMapper.Map(proposal, studentRep, employerRep);
    }

    public async Task<IReadOnlyList<ProposalDto>> GetMineAsync(
        Guid userId,
        string role,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Proposal> query = proposals.QueryNoTracking()
            .Include(p => p.Offer)
            .Include(p => p.Student).ThenInclude(s => s.User)
            .Include(p => p.Student).ThenInclude(s => s.Institution)
            .Include(p => p.Student).ThenInclude(s => s.Career)
            .Include(p => p.Student).ThenInclude(s => s.Commune)
            .Include(p => p.Student).ThenInclude(s => s.Categories).ThenInclude(c => c.Category)
            .Include(p => p.Student).ThenInclude(s => s.Languages).ThenInclude(l => l.Language)
            .Include(p => p.Student).ThenInclude(s => s.Availabilities)
            .Include(p => p.Employer).ThenInclude(e => e.User)
            .Include(p => p.Employer).ThenInclude(e => e.Commune)
            .AsSplitQuery();

        query = role switch
        {
            RoleNames.Estudiante => query.Where(p => p.StudentId == userId),
            RoleNames.Empleador => query.Where(p => p.EmployerId == userId),
            _ => query.Where(p => false),
        };

        var list = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        var studentIds = list.Select(p => p.StudentId).Distinct().ToList();
        var employerIds = list.Select(p => p.EmployerId).Distinct().ToList();
        var studentReps = await reputation.GetReputationsAsync(studentIds, cancellationToken);
        var employerReps = await reputation.GetReputationsAsync(employerIds, cancellationToken);

        return list.Select(p => ProposalMapper.Map(
            p,
            studentReps.GetValueOrDefault(p.StudentId, ReputationDto.Empty),
            employerReps.GetValueOrDefault(p.EmployerId, ReputationDto.Empty))).ToList();
    }

    public async Task RejectAsync(Guid studentId, Guid proposalId, CancellationToken cancellationToken = default)
    {
        var proposal = await proposals.Query()
            .Include(p => p.Offer)
            .Include(p => p.Employer).ThenInclude(e => e.User)
            .Include(p => p.Student).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(p => p.Id == proposalId, cancellationToken)
            ?? throw new NotFoundException("La propuesta no existe.");

        if (proposal.StudentId != studentId)
            throw new NotFoundException("La propuesta no existe.");

        if (proposal.Status != ProposalStatus.Pendiente)
            throw new ConflictException("La propuesta ya fue respondida.");

        proposal.Status = ProposalStatus.Rechazada;
        proposal.RespondedAt = DateTime.UtcNow;

        var application = await applications.Query()
            .FirstOrDefaultAsync(a => a.ProposalId == proposalId, cancellationToken);

        if (application is not null)
        {
            application.Status = ApplicationStatus.Rechazada;
            application.UpdatedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notifications.CreateAsync(
            proposal.EmployerId,
            NotificationType.PropuestaRechazada,
            "Propuesta rechazada",
            proposal.Offer is null
                ? "El estudiante rechazó tu propuesta de contacto."
                : $"El estudiante rechazó tu propuesta para \"{proposal.Offer.Title}\".",
            "/conexiones",
            cancellationToken);
    }

    private async Task<StudentProfile> LoadStudentAsync(Guid studentId, CancellationToken cancellationToken)
        => await students.QueryNoTracking()
               .Include(s => s.User)
               .Include(s => s.Institution)
               .Include(s => s.Career)
               .Include(s => s.Commune)
               .Include(s => s.Categories).ThenInclude(c => c.Category)
               .Include(s => s.Languages).ThenInclude(l => l.Language)
               .Include(s => s.Availabilities)
               .AsSplitQuery()
               .FirstOrDefaultAsync(s => s.UserId == studentId, cancellationToken)
           ?? throw new NotFoundException("El estudiante no existe.");

    private async Task<EmployerProfile> LoadEmployerAsync(Guid employerId, CancellationToken cancellationToken)
        => await employers.QueryNoTracking()
               .Include(e => e.User)
               .Include(e => e.Commune)
               .FirstOrDefaultAsync(e => e.UserId == employerId, cancellationToken)
           ?? throw new NotFoundException("El empleador no existe.");
}
