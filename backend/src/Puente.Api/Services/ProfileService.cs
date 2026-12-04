using Microsoft.EntityFrameworkCore;
using Puente.Api.Common;
using Puente.Api.Data.Entities;
using Puente.Api.Dtos;
using Puente.Api.Repositories;

namespace Puente.Api.Services;

public interface IProfileService
{
    Task<StudentMeDto> GetStudentMeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<StudentMeDto> UpdateStudentAsync(Guid userId, UpdateStudentRequest request, CancellationToken cancellationToken = default);
    Task UpdateAvailabilityAsync(Guid userId, UpdateAvailabilityRequest request, CancellationToken cancellationToken = default);
    Task<StudentPublicDto> GetStudentPublicAsync(
        Guid studentId,
        Guid? requesterId,
        CancellationToken cancellationToken = default);
    Task<PagedResult<StudentPublicDto>> SearchStudentsAsync(
        StudentSearchQuery query,
        Guid? requesterId,
        CancellationToken cancellationToken = default);
    Task<EmployerMeDto> GetEmployerMeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<EmployerMeDto> UpdateEmployerAsync(Guid userId, UpdateEmployerRequest request, CancellationToken cancellationToken = default);
    Task<EmployerMinimalDto> GetEmployerMinimalAsync(Guid employerId, CancellationToken cancellationToken = default);
    Task<StudentPrivateContactDto> GetStudentPrivateContactAsync(Guid studentId, CancellationToken cancellationToken = default);
}

public sealed class ProfileService(
    IRepository<StudentProfile> students,
    IRepository<EmployerProfile> employers,
    IRepository<ApplicationUser> users,
    IRepository<Institution> institutions,
    IRepository<Career> careers,
    IRepository<Commune> communes,
    IRepository<Category> categories,
    IRepository<Language> languages,
    IRepository<Connection> connections,
    IReputationService reputation,
    IUnitOfWork unitOfWork) : IProfileService
{
    private IQueryable<StudentProfile> StudentQuery() => students.QueryNoTracking()
        .Include(s => s.User)
        .Include(s => s.Institution)
        .Include(s => s.Career)
        .Include(s => s.Commune)
        .Include(s => s.Categories).ThenInclude(c => c.Category)
        .Include(s => s.Languages).ThenInclude(l => l.Language)
        .Include(s => s.Availabilities)
        .AsSplitQuery();

    private IQueryable<EmployerProfile> EmployerQuery() => employers.QueryNoTracking()
        .Include(e => e.User)
        .Include(e => e.Commune);

    public async Task<StudentMeDto> GetStudentMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var student = await StudentQuery()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de estudiante para este usuario.");

        var rep = await reputation.GetReputationAsync(userId, cancellationToken);
        return ToMe(student, rep);
    }

    public async Task<StudentMeDto> UpdateStudentAsync(
        Guid userId,
        UpdateStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var student = await students.Query()
            .Include(s => s.Categories)
            .Include(s => s.Languages)
            .Include(s => s.Availabilities)
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de estudiante para este usuario.");

        var user = await users.FindAsync(userId, cancellationToken)
                   ?? throw new NotFoundException("El usuario no existe.");

        var institutionExists = await institutions.QueryNoTracking()
            .AnyAsync(i => i.Id == request.InstitutionId && i.IsActive, cancellationToken);
        if (!institutionExists) throw FieldError("InstitutionId", "Selecciona una institución válida.");

        var careerExists = await careers.QueryNoTracking()
            .AnyAsync(c => c.Id == request.CareerId && c.IsActive, cancellationToken);
        if (!careerExists) throw FieldError("CareerId", "Selecciona una carrera válida.");

        if (request.CommuneId is { } communeId)
        {
            var exists = await communes.QueryNoTracking().AnyAsync(c => c.Id == communeId, cancellationToken);
            if (!exists) throw FieldError("CommuneId", "Selecciona una comuna válida.");
        }

        var categoryIds = request.CategoryIds.Distinct().ToList();
        if (categoryIds.Count > 3)
            throw FieldError("CategoryIds", "Puedes seleccionar hasta 3 habilidades.");
        if (categoryIds.Count > 0)
        {
            var found = await categories.QueryNoTracking()
                .CountAsync(c => categoryIds.Contains(c.Id) && c.IsActive, cancellationToken);
            if (found != categoryIds.Count) throw FieldError("CategoryIds", "Alguna categoría seleccionada no es válida.");
        }

        var languageIds = request.LanguageIds.Distinct().ToList();
        if (languageIds.Count > 3)
            throw FieldError("LanguageIds", "Puedes seleccionar hasta 3 idiomas.");
        if (languageIds.Count > 0)
        {
            var found = await languages.QueryNoTracking()
                .CountAsync(l => languageIds.Contains(l.Id) && l.IsActive, cancellationToken);
            if (found != languageIds.Count) throw FieldError("LanguageIds", "Algún idioma seleccionado no es válido.");
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = Common.Validation.ChileanPhoneAttribute.Normalize(request.Phone);
        user.UpdatedAt = DateTime.UtcNow;

        if (student.InstitutionId != request.InstitutionId)
            student.StudentVerifiedAt = null;

        student.InstitutionId = request.InstitutionId;
        student.CareerId = request.CareerId;
        student.CommuneId = request.CommuneId;
        student.CertificateFolio = request.CertificateFolio?.Trim();
        student.Biography = request.Biography?.Trim();
        student.UpdatedAt = DateTime.UtcNow;

        var currentCategoryIds = student.Categories.Select(c => c.CategoryId).ToHashSet();
        foreach (var existing in student.Categories.Where(c => !categoryIds.Contains(c.CategoryId)).ToList())
        {
            student.Categories.Remove(existing);
        }

        foreach (var categoryId in categoryIds.Where(id => !currentCategoryIds.Contains(id)))
        {
            student.Categories.Add(new StudentCategory { StudentId = student.UserId, CategoryId = categoryId });
        }

        var currentLanguageIds = student.Languages.Select(l => l.LanguageId).ToHashSet();
        foreach (var existing in student.Languages.Where(l => !languageIds.Contains(l.LanguageId)).ToList())
        {
            student.Languages.Remove(existing);
        }

        foreach (var languageId in languageIds.Where(id => !currentLanguageIds.Contains(id)))
        {
            student.Languages.Add(new StudentLanguage { StudentId = student.UserId, LanguageId = languageId });
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await StudentQuery().FirstAsync(s => s.UserId == userId, cancellationToken);
        var rep = await reputation.GetReputationAsync(userId, cancellationToken);
        return ToMe(updated, rep);
    }

    public async Task UpdateAvailabilityAsync(
        Guid userId,
        UpdateAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateAvailability(request.Items.Select(i => new AvailabilityItemDto(i.DayOfWeek, i.StartTime, i.EndTime)));

        var student = await students.Query()
            .Include(s => s.Availabilities)
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de estudiante para este usuario.");

        static string SlotKey(int day, TimeOnly start, TimeOnly end) => $"{day}|{start:HH:mm}|{end:HH:mm}";

        var requested = request.Items
            .Select(item => (item, key: SlotKey(item.DayOfWeek, item.StartTime, item.EndTime)))
            .ToList();

        var requestedKeys = requested.Select(r => r.key).ToHashSet(StringComparer.Ordinal);

        foreach (var existing in student.Availabilities
                     .Where(a => !requestedKeys.Contains(SlotKey(a.DayOfWeek, a.StartTime, a.EndTime)))
                     .ToList())
        {
            student.Availabilities.Remove(existing);
        }

        var existingKeys = student.Availabilities
            .Select(a => SlotKey(a.DayOfWeek, a.StartTime, a.EndTime))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var (item, key) in requested)
        {
            if (existingKeys.Contains(key)) continue;

            student.Availabilities.Add(new StudentAvailability
            {
                StudentId = userId,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
            });
        }

        student.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<StudentPublicDto> GetStudentPublicAsync(
        Guid studentId,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var student = await StudentQuery()
            .FirstOrDefaultAsync(s => s.UserId == studentId, cancellationToken)
            ?? throw new NotFoundException("El estudiante no existe.");

        Guid? connectionId = null;
        if (requesterId is { } employerId)
        {
            connectionId = await connections.QueryNoTracking()
                .Where(c => c.EmployerId == employerId && c.StudentId == studentId)
                .OrderByDescending(c => c.AcceptedAt)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var rep = await reputation.GetReputationAsync(studentId, cancellationToken);
        return Mappers.ToPublic(
            student,
            rep,
            connectionId,
            connectionId is not null ? student.PhotoFileId : null);
    }

    public async Task<PagedResult<StudentPublicDto>> SearchStudentsAsync(
        StudentSearchQuery query,
        Guid? requesterId,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(
            query.PageSize <= 0 ? PaginationDefaults.PageSize : query.PageSize,
            1,
            PaginationDefaults.MaxPageSize);

        var studentsQuery = students.QueryNoTracking()
            .Where(s => s.User.Status != AccountStatus.Bloqueada);

        if (!string.IsNullOrWhiteSpace(query.Query))
        {
            var term = $"%{query.Query.Trim()}%";
            studentsQuery = studentsQuery.Where(s =>
                EF.Functions.ILike(s.User.FirstName, term)
                || EF.Functions.ILike(s.User.LastName, term)
                || EF.Functions.ILike(s.Institution.Name, term)
                || EF.Functions.ILike(s.Career.Name, term));
        }

        if (query.InstitutionId is { } institutionId)
            studentsQuery = studentsQuery.Where(s => s.InstitutionId == institutionId);

        if (query.CareerId is { } careerId)
            studentsQuery = studentsQuery.Where(s => s.CareerId == careerId);

        if (query.CommuneId is { } communeId)
            studentsQuery = studentsQuery.Where(s => s.CommuneId == communeId);

        if (query.CategoryId is { } categoryId)
            studentsQuery = studentsQuery.Where(s => s.Categories.Any(c => c.CategoryId == categoryId));

        if (query.LanguageId is { } languageId)
            studentsQuery = studentsQuery.Where(s => s.Languages.Any(l => l.LanguageId == languageId));

        if (query.DayOfWeek is { } day)
        {
            if (query.StartTime is { } start && query.EndTime is { } end)
            {
                studentsQuery = studentsQuery.Where(s => s.Availabilities.Any(a =>
                    a.DayOfWeek == day && a.StartTime <= start && a.EndTime >= end));
            }
            else
            {
                studentsQuery = studentsQuery.Where(s => s.Availabilities.Any(a => a.DayOfWeek == day));
            }
        }

        var total = await studentsQuery.CountAsync(cancellationToken);

        studentsQuery = (query.Sort ?? "recent").ToLowerInvariant() switch
        {
            "name" => studentsQuery.OrderBy(s => s.User.FirstName).ThenBy(s => s.User.LastName),
            "oldest" => studentsQuery.OrderBy(s => s.User.CreatedAt),
            _ => studentsQuery.OrderByDescending(s => s.User.CreatedAt).ThenBy(s => s.UserId),
        };

        var pageIds = await studentsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => s.UserId)
            .ToListAsync(cancellationToken);

        var pageStudents = await StudentQuery()
            .Where(s => pageIds.Contains(s.UserId))
            .ToListAsync(cancellationToken);

        var ordered = pageIds
            .Select(id => pageStudents.FirstOrDefault(s => s.UserId == id))
            .Where(s => s is not null)
            .Cast<StudentProfile>()
            .ToList();

        var reps = await reputation.GetReputationsAsync(pageIds, cancellationToken);
        var connectedStudentIds = requesterId is { } employerId
            ? await connections.QueryNoTracking()
                .Where(c => c.EmployerId == employerId && pageIds.Contains(c.StudentId))
                .Select(c => c.StudentId)
                .Distinct()
                .ToListAsync(cancellationToken)
            : [];
        var connectedStudents = connectedStudentIds.ToHashSet();

        var items = ordered
            .Select(s => Mappers.ToPublic(
                s,
                reps.GetValueOrDefault(s.UserId, ReputationDto.Empty),
                photoFileId: connectedStudents.Contains(s.UserId) ? s.PhotoFileId : null))
            .ToList();

        return new PagedResult<StudentPublicDto>(items, page, pageSize, total);
    }

    public async Task<EmployerMeDto> GetEmployerMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var employer = await EmployerQuery().FirstOrDefaultAsync(e => e.UserId == userId, cancellationToken)
                       ?? throw new NotFoundException("No existe un perfil de empleador para este usuario.");

        var rep = await reputation.GetReputationAsync(userId, cancellationToken);
        return ToMe(employer, rep);
    }

    public async Task<EmployerMeDto> UpdateEmployerAsync(
        Guid userId,
        UpdateEmployerRequest request,
        CancellationToken cancellationToken = default)
    {
        var employer = await employers.Query()
            .FirstOrDefaultAsync(e => e.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("No existe un perfil de empleador para este usuario.");

        var user = await users.FindAsync(userId, cancellationToken)
                   ?? throw new NotFoundException("El usuario no existe.");

        var normalizedRut = Common.Validation.RutValidator.Normalize(request.Rut);
        var rutInUse = await employers.QueryNoTracking()
            .AnyAsync(e => e.Rut == normalizedRut && e.UserId != userId, cancellationToken);
        if (rutInUse) throw FieldError("Rut", "Este RUT ya está registrado en otra cuenta.");

        if (request.CommuneId is { } communeId)
        {
            var exists = await communes.QueryNoTracking().AnyAsync(c => c.Id == communeId, cancellationToken);
            if (!exists) throw FieldError("CommuneId", "Selecciona una comuna válida.");
        }

        if (employer.Type == EmployerType.PersonaNatural
            && (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName)))
        {
            throw new ValidationAppException("Como persona natural debes indicar nombres y apellidos.",
                new Dictionary<string, string[]>
                {
                    ["FirstName"] = ["Ingresa tus nombres."],
                    ["LastName"] = ["Ingresa tus apellidos."],
                });
        }

        if (employer.Type == EmployerType.Empresa && string.IsNullOrWhiteSpace(request.BusinessName))
        {
            throw FieldError("BusinessName", "Ingresa el nombre de la empresa.");
        }

        user.PhoneNumber = Common.Validation.ChileanPhoneAttribute.Normalize(request.Phone);
        user.UpdatedAt = DateTime.UtcNow;

        employer.Rut = normalizedRut;
        employer.FirstName = request.FirstName?.Trim();
        employer.LastName = request.LastName?.Trim();
        employer.BusinessName = request.BusinessName?.Trim();
        employer.LegalName = request.LegalName?.Trim();
        employer.CommuneId = request.CommuneId;
        employer.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await EmployerQuery().FirstAsync(e => e.UserId == userId, cancellationToken);
        var rep = await reputation.GetReputationAsync(userId, cancellationToken);
        return ToMe(updated, rep);
    }

    public async Task<EmployerMinimalDto> GetEmployerMinimalAsync(Guid employerId, CancellationToken cancellationToken = default)
    {
        var employer = await EmployerQuery().FirstOrDefaultAsync(e => e.UserId == employerId, cancellationToken)
                       ?? throw new NotFoundException("El empleador no existe.");

        var rep = await reputation.GetReputationAsync(employerId, cancellationToken);
        return Mappers.ToMinimal(employer, rep);
    }

    public async Task<StudentPrivateContactDto> GetStudentPrivateContactAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var student = await StudentQuery().FirstOrDefaultAsync(s => s.UserId == studentId, cancellationToken)
                      ?? throw new NotFoundException("El estudiante no existe.");

        return new StudentPrivateContactDto(
            student.User.FullName,
            student.User.Email ?? string.Empty,
            student.User.PhoneNumber,
            student.Biography,
            student.PhotoFileId,
            student.CertificateFileId,
            student.CertificateFolio);
    }

    private static void ValidateAvailability(IEnumerable<AvailabilityItemDto> items)
    {
        var list = items.ToList();

        foreach (var item in list)
        {
            if (item.DayOfWeek is < 1 or > 7)
                throw FieldError("Items", "El día debe estar entre 1 (lunes) y 7 (domingo).");

            if (item.StartTime >= item.EndTime)
                throw FieldError("Items", "La hora de inicio debe ser anterior a la hora de término.");
        }

        foreach (var group in list.GroupBy(i => i.DayOfWeek))
        {
            var ordered = group.OrderBy(i => i.StartTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i].StartTime < ordered[i - 1].EndTime)
                {
                    throw FieldError("Items", "Las franjas horarias de un mismo día no pueden superponerse.");
                }
            }
        }

        var duplicates = list
            .GroupBy(i => (i.DayOfWeek, i.StartTime, i.EndTime))
            .Any(g => g.Count() > 1);

        if (duplicates)
            throw FieldError("Items", "Hay franjas horarias duplicadas.");
    }

    private static ValidationAppException FieldError(string field, string message)
        => new(message, new Dictionary<string, string[]> { [field] = [message] });

    private static StudentMeDto ToMe(StudentProfile student, ReputationDto rep)
        => new(
            student.UserId,
            student.User.Email ?? string.Empty,
            student.User.PhoneNumber,
            student.User.FirstName,
            student.User.LastName,
            student.InstitutionId,
            student.Institution?.Name ?? string.Empty,
            student.CareerId,
            student.Career?.Name ?? string.Empty,
            student.CommuneId,
            student.Commune?.Name,
            student.CertificateFolio,
            student.Biography,
            student.PhotoFileId,
            student.CertificateFileId,
            student.StudentVerifiedAt,
            student.Categories
                .Select(c => new NamedItemDto(c.CategoryId, c.Category.Name))
                .OrderBy(c => c.Name)
                .ToList(),
            student.Languages
                .Select(l => new NamedItemDto(l.LanguageId, l.Language.Name))
                .OrderBy(l => l.Name)
                .ToList(),
            student.Availabilities
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilityItemDto(a.DayOfWeek, a.StartTime, a.EndTime))
                .ToList(),
            rep,
            student.User.SuspiciousReason is not null,
            student.User.SuspiciousReason,
            student.CreatedAt);

    private static EmployerMeDto ToMe(EmployerProfile employer, ReputationDto rep)
        => new(
            employer.UserId,
            employer.User.Email ?? string.Empty,
            employer.User.PhoneNumber,
            employer.Type,
            employer.Rut,
            employer.BusinessName,
            employer.LegalName,
            employer.FirstName,
            employer.LastName,
            employer.CommuneId,
            employer.Commune?.Name,
            rep,
            employer.User.SuspiciousReason is not null,
            employer.User.SuspiciousReason,
            employer.CreatedAt);
}
