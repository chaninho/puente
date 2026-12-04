using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IOfferService
{
    Task<OfferDetailDto> CreateAsync(Guid employerId, CreateOfferRequest request, CancellationToken cancellationToken = default);
    Task<OfferDetailDto> UpdateAsync(Guid employerId, Guid offerId, UpdateOfferRequest request, CancellationToken cancellationToken = default);
    Task<OfferDetailDto> CloseAsync(Guid employerId, Guid offerId, CancellationToken cancellationToken = default);
    Task<OfferDetailDto> GetByIdAsync(Guid offerId, Guid? requesterId, bool isStudent, CancellationToken cancellationToken = default);
    Task<PagedResult<OfferListItemDto>> SearchAsync(OfferSearchQuery query, Guid? requesterId, bool isStudent, CancellationToken cancellationToken = default);
    Task<PagedResult<OfferListItemDto>> GetMineAsync(Guid employerId, int page, int pageSize, CancellationToken cancellationToken = default);
}

public sealed class OfferService(
    IRepository<Offer> offers,
    IRepository<OfferApplication> applications,
    IRepository<EmployerProfile> employers,
    IRepository<StudentProfile> students,
    IRepository<Category> categories,
    IRepository<Career> careers,
    IRepository<Commune> communes,
    IReputationService reputation,
    IGateService gate,
    IUnitOfWork unitOfWork) : IOfferService
{
    public async Task<OfferDetailDto> CreateAsync(
        Guid employerId,
        CreateOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        await gate.EnsureCanPublishAsync(employerId, cancellationToken);
        await ValidateRequestAsync(request, cancellationToken);

        var employer = await employers.QueryNoTracking()
            .AnyAsync(e => e.UserId == employerId, cancellationToken);
        if (!employer) throw new ForbiddenException("Solo un empleador puede publicar ofertas.");

        var offer = new Offer
        {
            EmployerId = employerId,
            Title = request.Title.Trim(),
            Type = request.Type,
            Description = request.Description.Trim(),
            CommuneId = request.CommuneId,
            StartDate = request.StartDate,
            EndDate = request.IsIndefinite ? null : request.EndDate,
            ApproximateDuration = request.ApproximateDuration?.Trim(),
            WorkDaysCount = request.Type == OfferType.Puntual ? request.WorkDaysCount : null,
            IsIndefinite = request.IsIndefinite,
            IsScheduleFlexible = request.IsScheduleFlexible,
            Amount = request.IsNegotiable ? request.Amount : request.Amount,
            PaymentUnit = request.Amount is null ? null : request.PaymentUnit ?? DefaultUnit(request.Type),
            IsNegotiable = request.IsNegotiable,
            Status = OfferStatus.Abierta,
        };

        foreach (var availability in request.Availabilities)
        {
            offer.Availabilities.Add(new OfferAvailability
            {
                DayOfWeek = availability.DayOfWeek,
                StartTime = availability.StartTime,
                EndTime = availability.EndTime,
            });
        }

        foreach (var categoryId in request.CategoryIds.Distinct())
            offer.Categories.Add(new OfferCategory { CategoryId = categoryId });

        foreach (var careerId in request.CareerIds.Distinct())
            offer.Careers.Add(new OfferCareer { CareerId = careerId });

        await offers.AddAsync(offer, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(offer.Id, employerId, false, cancellationToken);
    }

    public async Task<OfferDetailDto> UpdateAsync(
        Guid employerId,
        Guid offerId,
        UpdateOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        await gate.EnsureCanPublishAsync(employerId, cancellationToken);
        await ValidateRequestAsync(request, cancellationToken);

        var offer = await offers.Query()
            .Include(o => o.Availabilities)
            .Include(o => o.Categories)
            .Include(o => o.Careers)
            .FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException("La oferta no existe.");

        if (offer.EmployerId != employerId) throw new NotFoundException("La oferta no existe.");
        if (offer.Status == OfferStatus.Cerrada) throw new ConflictException("No puedes editar una oferta cerrada.");

        offer.Title = request.Title.Trim();
        offer.Type = request.Type;
        offer.Description = request.Description.Trim();
        offer.CommuneId = request.CommuneId;
        offer.StartDate = request.StartDate;
        offer.EndDate = request.IsIndefinite ? null : request.EndDate;
        offer.ApproximateDuration = request.ApproximateDuration?.Trim();
        offer.WorkDaysCount = request.Type == OfferType.Puntual ? request.WorkDaysCount : null;
        offer.IsIndefinite = request.IsIndefinite;
        offer.IsScheduleFlexible = request.IsScheduleFlexible;
        offer.Amount = request.Amount;
        offer.PaymentUnit = request.Amount is null ? null : request.PaymentUnit ?? DefaultUnit(request.Type);
        offer.IsNegotiable = request.IsNegotiable;
        offer.UpdatedAt = DateTime.UtcNow;

        offer.Availabilities.Clear();
        foreach (var availability in request.Availabilities)
        {
            offer.Availabilities.Add(new OfferAvailability
            {
                OfferId = offer.Id,
                DayOfWeek = availability.DayOfWeek,
                StartTime = availability.StartTime,
                EndTime = availability.EndTime,
            });
        }

        var categoryIds = request.CategoryIds.Distinct().ToList();
        foreach (var existing in offer.Categories.Where(c => !categoryIds.Contains(c.CategoryId)).ToList())
            offer.Categories.Remove(existing);
        foreach (var categoryId in categoryIds.Where(id => offer.Categories.All(c => c.CategoryId != id)))
            offer.Categories.Add(new OfferCategory { OfferId = offer.Id, CategoryId = categoryId });

        var careerIds = request.CareerIds.Distinct().ToList();
        foreach (var existing in offer.Careers.Where(c => !careerIds.Contains(c.CareerId)).ToList())
            offer.Careers.Remove(existing);
        foreach (var careerId in careerIds.Where(id => offer.Careers.All(c => c.CareerId != id)))
            offer.Careers.Add(new OfferCareer { OfferId = offer.Id, CareerId = careerId });

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(offer.Id, employerId, false, cancellationToken);
    }

    public async Task<OfferDetailDto> CloseAsync(
        Guid employerId,
        Guid offerId,
        CancellationToken cancellationToken = default)
    {
        var offer = await offers.Query().FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken)
                    ?? throw new NotFoundException("La oferta no existe.");

        if (offer.EmployerId != employerId) throw new NotFoundException("La oferta no existe.");

        if (offer.Status != OfferStatus.Cerrada)
        {
            offer.Status = OfferStatus.Cerrada;
            offer.UpdatedAt = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GetByIdAsync(offer.Id, employerId, false, cancellationToken);
    }

    public async Task<OfferDetailDto> GetByIdAsync(
        Guid offerId,
        Guid? requesterId,
        bool isStudent,
        CancellationToken cancellationToken = default)
    {
        var offer = await DetailedQuery()
            .FirstOrDefaultAsync(o => o.Id == offerId, cancellationToken)
            ?? throw new NotFoundException("La oferta no existe.");

        var employerRep = await reputation.GetReputationAsync(offer.EmployerId, cancellationToken);
        var applicationCount = await applications.QueryNoTracking()
            .CountAsync(a => a.OfferId == offerId, cancellationToken);

        ApplicationStatus? myApplicationStatus = null;
        if (requesterId is { } uid)
        {
            myApplicationStatus = await applications.QueryNoTracking()
                .Where(a => a.OfferId == offerId && a.StudentId == uid)
                .Select(a => (ApplicationStatus?)a.Status)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var hasApplied = myApplicationStatus is not null;

        bool? availabilityMatch = null;
        if (isStudent && requesterId is { } studentId)
        {
            var studentAvailabilities = await students.QueryNoTracking()
                .Where(s => s.UserId == studentId)
                .SelectMany(s => s.Availabilities)
                .ToListAsync(cancellationToken);

            availabilityMatch = ComputeAvailabilityMatch(
                studentAvailabilities,
                offer.Availabilities.ToList(),
                offer.IsScheduleFlexible);
        }

        var isOwner = requesterId is { } rid && rid == offer.EmployerId;

        return new OfferDetailDto(
            offer.Id,
            offer.Title,
            offer.Type,
            offer.Description,
            MapCategories(offer),
            MapCareers(offer),
            new NamedItemDto(offer.CommuneId, offer.Commune.Name),
            Mappers.ToMinimal(offer.Employer, employerRep),
            offer.Amount,
            offer.PaymentUnit,
            offer.IsNegotiable,
            offer.IsIndefinite,
            offer.IsScheduleFlexible,
            offer.StartDate,
            offer.EndDate,
            offer.ApproximateDuration,
            offer.WorkDaysCount,
            offer.Status,
            offer.CreatedAt,
            offer.Availabilities
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilityItemDto(a.DayOfWeek, a.StartTime, a.EndTime))
                .ToList(),
            applicationCount,
            hasApplied,
            myApplicationStatus,
            isOwner,
            isStudent && offer.Status == OfferStatus.Abierta && !hasApplied,
            availabilityMatch);
    }

    public async Task<PagedResult<OfferListItemDto>> SearchAsync(
        OfferSearchQuery query,
        Guid? requesterId,
        bool isStudent,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(
            query.PageSize <= 0 ? PaginationDefaults.PageSize : query.PageSize,
            1,
            PaginationDefaults.MaxPageSize);

        var offersQuery = offers.QueryNoTracking()
            .Where(o => o.Employer.User.Status != AccountStatus.Bloqueada);

        var hasChipFilter = query.MatchCareer || query.MatchSkills || query.MatchSchedule || query.MatchRegion;
        if (hasChipFilter)
        {
            var chipPredicate = await BuildChipPredicateAsync(query, requesterId, isStudent, cancellationToken);
            if (chipPredicate is null)
                return new PagedResult<OfferListItemDto>([], page, pageSize, 0);

            offersQuery = offersQuery.Where(chipPredicate);
        }

        if (query.OnlyOpen) offersQuery = offersQuery.Where(o => o.Status == OfferStatus.Abierta);
        if (query.Status is { } status) offersQuery = offersQuery.Where(o => o.Status == status);

        if (!string.IsNullOrWhiteSpace(query.Query))
        {
            var term = $"%{query.Query.Trim()}%";
            offersQuery = offersQuery.Where(o =>
                EF.Functions.ILike(o.Title, term)
                || EF.Functions.ILike(o.Description, term)
                || o.Categories.Any(c => EF.Functions.ILike(c.Category.Name, term)));
        }

        if (query.CategoryId is { } categoryId)
            offersQuery = offersQuery.Where(o => o.Categories.Any(c => c.CategoryId == categoryId));

        if (query.CommuneId is { } communeId)
            offersQuery = offersQuery.Where(o => o.CommuneId == communeId);

        if (query.Type is { } type)
            offersQuery = offersQuery.Where(o => o.Type == type);

        if (query.MinAmount is { } minAmount)
            offersQuery = offersQuery.Where(o => o.Amount >= minAmount);

        if (query.MaxAmount is { } maxAmount)
            offersQuery = offersQuery.Where(o => o.Amount <= maxAmount);

        var selectedDays = (query.Days ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(day => int.TryParse(day, out var value) ? value : 0)
            .Where(day => day is >= 1 and <= 7)
            .Distinct()
            .ToArray();

        if (selectedDays.Length > 0)
        {
            offersQuery = offersQuery.Where(o =>
                o.Availabilities.Any(a => selectedDays.Contains(a.DayOfWeek)));
        }

        var total = await offersQuery.CountAsync(cancellationToken);

        offersQuery = (query.Sort ?? "recent").ToLowerInvariant() switch
        {
            "oldest" => offersQuery.OrderBy(o => o.CreatedAt),
            "amount_desc" => offersQuery.OrderByDescending(o => o.Amount).ThenByDescending(o => o.CreatedAt),
            "amount_asc" => offersQuery.OrderBy(o => o.Amount).ThenByDescending(o => o.CreatedAt),
            "title" => offersQuery.OrderBy(o => o.Title),
            _ => offersQuery.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id),
        };

        var pageIds = await offersQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => o.Id)
            .ToListAsync(cancellationToken);

        var pageOffers = await DetailedQuery()
            .Where(o => pageIds.Contains(o.Id))
            .ToListAsync(cancellationToken);

        var ordered = pageIds
            .Select(id => pageOffers.FirstOrDefault(o => o.Id == id))
            .Where(o => o is not null)
            .Cast<Offer>()
            .ToList();

        var applicationCounts = await applications.QueryNoTracking()
            .Where(a => pageIds.Contains(a.OfferId))
            .GroupBy(a => a.OfferId)
            .Select(g => new { OfferId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OfferId, x => x.Count, cancellationToken);

        var appliedStatuses = new Dictionary<Guid, ApplicationStatus>();
        List<StudentAvailability> studentAvailabilities = [];

        if (isStudent && requesterId is { } studentId)
        {
            appliedStatuses = (await applications.QueryNoTracking()
                    .Where(a => a.StudentId == studentId && pageIds.Contains(a.OfferId))
                    .Select(a => new { a.OfferId, a.Status })
                    .ToListAsync(cancellationToken))
                .ToDictionary(a => a.OfferId, a => a.Status);

            studentAvailabilities = await students.QueryNoTracking()
                .Where(s => s.UserId == studentId)
                .SelectMany(s => s.Availabilities)
                .ToListAsync(cancellationToken);
        }

        ApplicationStatus? MyStatus(Guid offerId)
            => appliedStatuses.TryGetValue(offerId, out var status) ? status : null;

        var employerIds = ordered.Select(o => o.EmployerId).Distinct().ToList();
        var reps = await reputation.GetReputationsAsync(employerIds, cancellationToken);

        var items = ordered.Select(o => new OfferListItemDto(
            o.Id,
            o.Title,
            o.Type,
            o.Description,
            MapCategories(o),
            MapCareers(o),
            new NamedItemDto(o.CommuneId, o.Commune.Name),
            Mappers.ToMinimal(o.Employer, reps.GetValueOrDefault(o.EmployerId, ReputationDto.Empty)),
            o.Amount,
            o.PaymentUnit,
            o.IsNegotiable,
            o.IsIndefinite,
            o.IsScheduleFlexible,
            o.StartDate,
            o.EndDate,
            o.ApproximateDuration,
            o.WorkDaysCount,
            o.Status,
            o.CreatedAt,
            applicationCounts.GetValueOrDefault(o.Id),
            appliedStatuses.ContainsKey(o.Id),
            MyStatus(o.Id),
            isStudent
                ? ComputeAvailabilityMatch(
                    studentAvailabilities,
                    o.Availabilities.ToList(),
                    o.IsScheduleFlexible)
                : null)).ToList();

        return new PagedResult<OfferListItemDto>(items, page, pageSize, total);
    }

    public async Task<PagedResult<OfferListItemDto>> GetMineAsync(
        Guid employerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(
            pageSize <= 0 ? PaginationDefaults.PageSize : pageSize,
            1,
            PaginationDefaults.MaxPageSize);

        var baseQuery = offers.QueryNoTracking()
            .Where(o => o.EmployerId == employerId)
            .OrderByDescending(o => o.CreatedAt);

        var total = await baseQuery.CountAsync(cancellationToken);

        var pageIds = await baseQuery
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .Select(o => o.Id)
            .ToListAsync(cancellationToken);

        var pageOffers = await DetailedQuery()
            .Where(o => pageIds.Contains(o.Id))
            .ToListAsync(cancellationToken);

        var ordered = pageIds
            .Select(id => pageOffers.FirstOrDefault(o => o.Id == id))
            .Where(o => o is not null)
            .Cast<Offer>()
            .ToList();

        var applicationCounts = await applications.QueryNoTracking()
            .Where(a => pageIds.Contains(a.OfferId))
            .GroupBy(a => a.OfferId)
            .Select(g => new { OfferId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OfferId, x => x.Count, cancellationToken);

        var employerRep = await reputation.GetReputationAsync(employerId, cancellationToken);

        var items = ordered.Select(o => new OfferListItemDto(
            o.Id,
            o.Title,
            o.Type,
            o.Description,
            MapCategories(o),
            MapCareers(o),
            new NamedItemDto(o.CommuneId, o.Commune.Name),
            Mappers.ToMinimal(o.Employer, employerRep),
            o.Amount,
            o.PaymentUnit,
            o.IsNegotiable,
            o.IsIndefinite,
            o.IsScheduleFlexible,
            o.StartDate,
            o.EndDate,
            o.ApproximateDuration,
            o.WorkDaysCount,
            o.Status,
            o.CreatedAt,
            applicationCounts.GetValueOrDefault(o.Id),
            false,
            null,
            null)).ToList();

        return new PagedResult<OfferListItemDto>(items, normalizedPage, normalizedSize, total);
    }

    private IQueryable<Offer> DetailedQuery() => offers.QueryNoTracking()
        .Include(o => o.Employer).ThenInclude(e => e.User)
        .Include(o => o.Employer).ThenInclude(e => e.Commune)
        .Include(o => o.Categories).ThenInclude(c => c.Category)
        .Include(o => o.Careers).ThenInclude(c => c.Career)
        .Include(o => o.Commune)
        .Include(o => o.Availabilities)
        .AsSplitQuery();

    private async Task ValidateRequestAsync(CreateOfferRequest request, CancellationToken cancellationToken)
    {
        if (request.Type == OfferType.Puntual)
        {
            if (request.IsIndefinite)
                throw FieldError("IsIndefinite", "Una tarea puntual no puede marcarse como indefinida.");
            if (request.StartDate is null || request.EndDate is null)
                throw FieldError("StartDate", "Una tarea puntual requiere fecha de inicio y de término.");
            if (request.EndDate < request.StartDate)
                throw FieldError("EndDate", "La fecha de término debe ser posterior o igual a la de inicio.");
        }
        else
        {
            if (request.StartDate is null)
                throw FieldError("StartDate", "Un trabajo fijo requiere fecha de inicio.");
            if (!request.IsIndefinite && request.EndDate is null)
                throw FieldError("EndDate", "Indica la fecha de término o marca la oferta como indefinida.");
            if (request.EndDate is { } end && request.StartDate is { } start && end < start)
                throw FieldError("EndDate", "La fecha de término debe ser posterior o igual a la de inicio.");
        }

        if (request.Description.Any(char.IsDigit))
            throw FieldError("Description", "La descripción no puede contener números.");

        if (request.Type == OfferType.Puntual && request.WorkDaysCount is { } workDays)
        {
            var rangeDays = request.EndDate!.Value.DayNumber - request.StartDate!.Value.DayNumber + 1;
            if (workDays < 1 || workDays > rangeDays)
            {
                throw FieldError(
                    "WorkDaysCount",
                    $"La cantidad de días debe estar entre 1 y {rangeDays}.");
            }
        }

        if (!request.IsNegotiable && request.Amount is null or <= 0)
            throw FieldError("Amount", "Indica un monto referencial o marca la opción A convenir.");

        if (request.Amount is < 0)
            throw FieldError("Amount", "El monto no puede ser negativo.");

        if (request.Amount is > 99_999_999)
            throw FieldError("Amount", "El monto no puede superar $99.999.999.");

        if (request.Amount is { } amount && amount % 1000 != 0)
            throw FieldError("Amount", "El monto debe terminar en 000 (múltiplo de 1.000).");

        if (request.Amount is not null && request.PaymentUnit is null)
            throw FieldError("PaymentUnit", "Indica la unidad de cobro del monto.");

        var categoryIds = request.CategoryIds.Distinct().ToList();
        if (categoryIds.Count == 0)
            throw FieldError("CategoryIds", "Selecciona al menos una habilidad.");
        if (categoryIds.Count > 3)
            throw FieldError("CategoryIds", "Puedes seleccionar hasta 3 habilidades.");

        var foundCategories = await categories.QueryNoTracking()
            .CountAsync(c => categoryIds.Contains(c.Id) && c.IsActive, cancellationToken);
        if (foundCategories != categoryIds.Count)
            throw FieldError("CategoryIds", "Alguna habilidad seleccionada no es válida.");

        var careerIds = request.CareerIds.Distinct().ToList();
        if (careerIds.Count > 3)
            throw FieldError("CareerIds", "Puedes seleccionar hasta 3 carreras.");

        if (careerIds.Count > 0)
        {
            var foundCareers = await careers.QueryNoTracking()
                .CountAsync(c => careerIds.Contains(c.Id) && c.IsActive, cancellationToken);
            if (foundCareers != careerIds.Count)
                throw FieldError("CareerIds", "Alguna carrera seleccionada no es válida.");
        }

        var communeExists = await communes.QueryNoTracking()
            .AnyAsync(c => c.Id == request.CommuneId, cancellationToken);
        if (!communeExists) throw FieldError("CommuneId", "Selecciona una comuna válida.");

        ValidateAvailabilities(request.Availabilities);
    }

    private static void ValidateAvailabilities(IReadOnlyList<OfferAvailabilityItemRequest> availabilities)
    {
        foreach (var item in availabilities)
        {
            if (item.DayOfWeek is < 1 or > 7)
                throw FieldError("Availabilities", "El día debe estar entre 1 (lunes) y 7 (domingo).");
            if (item.StartTime >= item.EndTime)
                throw FieldError("Availabilities", "La hora de inicio debe ser anterior a la hora de término.");
        }

        foreach (var group in availabilities.GroupBy(a => a.DayOfWeek))
        {
            var ordered = group.OrderBy(a => a.StartTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i].StartTime < ordered[i - 1].EndTime)
                    throw FieldError("Availabilities", "Las franjas horarias de un mismo día no pueden superponerse.");
            }
        }
    }

    private async Task<Expression<Func<Offer, bool>>?> BuildChipPredicateAsync(
        OfferSearchQuery query,
        Guid? requesterId,
        bool isStudent,
        CancellationToken cancellationToken)
    {
        if (!isStudent || requesterId is not { } studentId) return null;

        var student = await students.QueryNoTracking()
            .Where(s => s.UserId == studentId)
            .Select(s => new
            {
                s.CareerId,
                Region = s.Commune != null ? s.Commune.Region : null,
                CategoryIds = s.Categories.Select(c => c.CategoryId).ToList(),
                Availabilities = s.Availabilities
                    .Select(a => new { a.DayOfWeek, a.StartTime, a.EndTime })
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (student is null) return null;

        Expression<Func<Offer, bool>>? predicate = null;

        if (query.MatchCareer)
            predicate = Combine(predicate, o => o.Careers.Any(c => c.CareerId == student.CareerId));

        if (query.MatchRegion && student.Region is { } region)
            predicate = Combine(predicate, o => o.Commune.Region == region);

        if (query.MatchSkills && student.CategoryIds.Count > 0)
        {
            var categoryIds = student.CategoryIds;
            predicate = Combine(predicate, o => o.Categories.Any(c => categoryIds.Contains(c.CategoryId)));
        }

        if (query.MatchSchedule)
        {
            Expression<Func<Offer, bool>>? schedulePredicate = o => o.IsScheduleFlexible;

            foreach (var availability in student.Availabilities)
            {
                var day = availability.DayOfWeek;
                var start = availability.StartTime;
                var end = availability.EndTime;

                schedulePredicate = Combine(schedulePredicate, o => o.Availabilities.Any(a =>
                    a.DayOfWeek == day
                    && a.StartTime >= start
                    && a.EndTime <= end));
            }

            if (schedulePredicate is not null)
                predicate = Combine(predicate, schedulePredicate);
        }

        return predicate;
    }

    private static Expression<Func<Offer, bool>> Combine(
        Expression<Func<Offer, bool>>? current,
        Expression<Func<Offer, bool>> next)
        => current is null ? next : current.OrElse(next);

    private static IReadOnlyList<NamedItemDto> MapCategories(Offer offer)
        => offer.Categories
            .OrderBy(c => c.Category.Name)
            .Select(c => new NamedItemDto(c.CategoryId, c.Category.Name))
            .ToList();

    private static IReadOnlyList<NamedItemDto> MapCareers(Offer offer)
        => offer.Careers
            .OrderBy(c => c.Career.Name)
            .Select(c => new NamedItemDto(c.CareerId, c.Career.Name))
            .ToList();

    private static PaymentUnit DefaultUnit(OfferType type)
        => type == OfferType.Puntual ? PaymentUnit.Total : PaymentUnit.Mes;

    private static bool? ComputeAvailabilityMatch(
        IReadOnlyCollection<StudentAvailability> studentAvailabilities,
        IReadOnlyCollection<OfferAvailability> offerAvailabilities,
        bool isScheduleFlexible)
    {
        if (isScheduleFlexible) return true;
        if (studentAvailabilities.Count == 0 || offerAvailabilities.Count == 0) return null;

        return AvailabilityMatcher.Matches(studentAvailabilities, offerAvailabilities);
    }

    private static ValidationAppException FieldError(string field, string message)
        => new(message, new Dictionary<string, string[]> { [field] = [message] });
}
