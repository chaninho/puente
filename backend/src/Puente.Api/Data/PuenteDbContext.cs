using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Puente.Api.Data.Entities;

namespace Puente.Api.Data;

public class PuenteDbContext(DbContextOptions<PuenteDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<EmployerProfile> EmployerProfiles => Set<EmployerProfile>();
    public DbSet<Institution> Institutions => Set<Institution>();
    public DbSet<InstitutionalDomain> InstitutionalDomains => Set<InstitutionalDomain>();
    public DbSet<Commune> Communes => Set<Commune>();
    public DbSet<Career> Careers => Set<Career>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<StudentAvailability> StudentAvailabilities => Set<StudentAvailability>();
    public DbSet<StudentCategory> StudentCategories => Set<StudentCategory>();
    public DbSet<StudentLanguage> StudentLanguages => Set<StudentLanguage>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<OfferAvailability> OfferAvailabilities => Set<OfferAvailability>();
    public DbSet<OfferApplication> OfferApplications => Set<OfferApplication>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Connection> Connections => Set<Connection>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<AssignedTag> AssignedTags => Set<AssignedTag>();
    public DbSet<Penalty> Penalties => Set<Penalty>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ConfigurationEntry> ConfigurationEntries => Set<ConfigurationEntry>();
    public DbSet<AccountReview> AccountReviews => Set<AccountReview>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailVerificationCode> EmailVerificationCodes => Set<EmailVerificationCode>();
    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
    public DbSet<StudentVerificationCode> StudentVerificationCodes => Set<StudentVerificationCode>();
    public DbSet<QuotaBalance> QuotaBalances => Set<QuotaBalance>();
    public DbSet<QuotaConsumption> QuotaConsumptions => Set<QuotaConsumption>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<BillingEvent> BillingEvents => Set<BillingEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FirstName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.LastName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.SuspiciousReason).HasMaxLength(500);
            entity.HasIndex(u => u.Status);
        });

        modelBuilder.Entity<StudentProfile>(entity =>
        {
            entity.HasKey(s => s.UserId);
            entity.Property(s => s.CertificateFolio).HasMaxLength(120);
            entity.Property(s => s.Biography).HasMaxLength(1200);

            entity.HasOne(s => s.User)
                .WithOne(u => u.StudentProfile)
                .HasForeignKey<StudentProfile>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(s => s.Institution)
                .WithMany(i => i.Students)
                .HasForeignKey(s => s.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Career)
                .WithMany(c => c.Students)
                .HasForeignKey(s => s.CareerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(s => s.Commune)
                .WithMany()
                .HasForeignKey(s => s.CommuneId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.PhotoFile)
                .WithMany()
                .HasForeignKey(s => s.PhotoFileId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(s => s.CertificateFile)
                .WithMany()
                .HasForeignKey(s => s.CertificateFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EmployerProfile>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.Rut).HasMaxLength(20).IsRequired();
            entity.Property(e => e.BusinessName).HasMaxLength(200);
            entity.Property(e => e.LegalName).HasMaxLength(200);
            entity.Property(e => e.FirstName).HasMaxLength(120);
            entity.Property(e => e.LastName).HasMaxLength(120);
            entity.HasIndex(e => e.Rut).IsUnique();

            entity.HasOne(e => e.User)
                .WithOne(u => u.EmployerProfile)
                .HasForeignKey<EmployerProfile>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Commune)
                .WithMany()
                .HasForeignKey(e => e.CommuneId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Institution>(entity =>
        {
            entity.Property(i => i.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(i => i.Name).IsUnique();
        });

        modelBuilder.Entity<InstitutionalDomain>(entity =>
        {
            entity.Property(d => d.Domain).HasMaxLength(200).IsRequired();
            entity.HasIndex(d => d.Domain).IsUnique();
            entity.HasOne(d => d.Institution)
                .WithMany(i => i.Domains)
                .HasForeignKey(d => d.InstitutionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Commune>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Region).HasMaxLength(120).IsRequired();
            entity.HasIndex(c => new { c.Name, c.Region }).IsUnique();
        });

        modelBuilder.Entity<Career>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Language>(entity =>
        {
            entity.Property(l => l.Name).HasMaxLength(80).IsRequired();
            entity.HasIndex(l => l.Name).IsUnique();
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.Property(t => t.Text).HasMaxLength(160).IsRequired();
            entity.HasIndex(t => new { t.Text, t.TargetRole }).IsUnique();
        });

        modelBuilder.Entity<StudentAvailability>(entity =>
        {
            entity.HasIndex(a => a.StudentId);
            entity.HasIndex(a => new { a.StudentId, a.DayOfWeek, a.StartTime, a.EndTime }).IsUnique();
            entity.HasOne(a => a.Student)
                .WithMany(s => s.Availabilities)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StudentCategory>(entity =>
        {
            entity.HasKey(sc => new { sc.StudentId, sc.CategoryId });
            entity.HasOne(sc => sc.Student)
                .WithMany(s => s.Categories)
                .HasForeignKey(sc => sc.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(sc => sc.Category)
                .WithMany(c => c.Students)
                .HasForeignKey(sc => sc.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StudentLanguage>(entity =>
        {
            entity.HasKey(sl => new { sl.StudentId, sl.LanguageId });
            entity.HasOne(sl => sl.Student)
                .WithMany(s => s.Languages)
                .HasForeignKey(sl => sl.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(sl => sl.Language)
                .WithMany(l => l.Students)
                .HasForeignKey(sl => sl.LanguageId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Offer>(entity =>
        {
            entity.Property(o => o.Title).HasMaxLength(180).IsRequired();
            entity.Property(o => o.Description).HasMaxLength(4000).IsRequired();
            entity.Property(o => o.ApproximateDuration).HasMaxLength(120);
            entity.Property(o => o.Amount).HasPrecision(12, 2);
            entity.HasIndex(o => o.Status);
            entity.HasIndex(o => o.CreatedAt);
            entity.HasIndex(o => o.CommuneId);

            entity.HasOne(o => o.Employer)
                .WithMany(e => e.Offers)
                .HasForeignKey(o => o.EmployerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(o => o.Commune)
                .WithMany()
                .HasForeignKey(o => o.CommuneId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OfferAvailability>(entity =>
        {
            entity.HasIndex(a => a.OfferId);
            entity.HasIndex(a => new { a.OfferId, a.DayOfWeek, a.StartTime, a.EndTime }).IsUnique();
            entity.HasOne(a => a.Offer)
                .WithMany(o => o.Availabilities)
                .HasForeignKey(a => a.OfferId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OfferCategory>(entity =>
        {
            entity.HasKey(oc => new { oc.OfferId, oc.CategoryId });
            entity.HasIndex(oc => oc.CategoryId);

            entity.HasOne(oc => oc.Offer)
                .WithMany(o => o.Categories)
                .HasForeignKey(oc => oc.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oc => oc.Category)
                .WithMany(c => c.OfferCategories)
                .HasForeignKey(oc => oc.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OfferCareer>(entity =>
        {
            entity.HasKey(oc => new { oc.OfferId, oc.CareerId });
            entity.HasIndex(oc => oc.CareerId);

            entity.HasOne(oc => oc.Offer)
                .WithMany(o => o.Careers)
                .HasForeignKey(oc => oc.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oc => oc.Career)
                .WithMany(c => c.OfferCareers)
                .HasForeignKey(oc => oc.CareerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OfferApplication>(entity =>
        {
            entity.HasIndex(a => new { a.OfferId, a.StudentId }).IsUnique();
            entity.HasIndex(a => new { a.StudentId, a.Status });

            entity.HasOne(a => a.Offer)
                .WithMany(o => o.Applications)
                .HasForeignKey(a => a.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Student)
                .WithMany(s => s.Applications)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Proposal)
                .WithOne(p => p.Application)
                .HasForeignKey<OfferApplication>(a => a.ProposalId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Proposal>(entity =>
        {
            entity.HasIndex(p => new { p.StudentId, p.Status });
            entity.HasIndex(p => new { p.EmployerId, p.Status });
            entity.Property(p => p.EstimatedContactTime).HasMaxLength(120);

            entity.HasOne(p => p.Student)
                .WithMany(s => s.Proposals)
                .HasForeignKey(p => p.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.Employer)
                .WithMany(e => e.Proposals)
                .HasForeignKey(p => p.EmployerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.Offer)
                .WithMany(o => o.Proposals)
                .HasForeignKey(p => p.OfferId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Connection>(entity =>
        {
            entity.HasIndex(c => c.ProposalId).IsUnique();
            entity.HasIndex(c => new { c.StudentId, c.Status });
            entity.HasIndex(c => new { c.EmployerId, c.Status });

            entity.HasOne(c => c.Proposal)
                .WithOne(p => p.Connection)
                .HasForeignKey<Connection>(c => c.ProposalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Student)
                .WithMany(s => s.Connections)
                .HasForeignKey(c => c.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Employer)
                .WithMany(e => e.Connections)
                .HasForeignKey(c => c.EmployerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Offer)
                .WithMany(o => o.Connections)
                .HasForeignKey(c => c.OfferId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Rating>(entity =>
        {
            entity.HasIndex(r => new { r.ConnectionId, r.EvaluatorId }).IsUnique();
            entity.HasIndex(r => new { r.EvaluatedId, r.EvaluatorRole });
            entity.ToTable(t => t.HasCheckConstraint("CK_Ratings_Score", "\"Score\" IS NULL OR (\"Score\" >= 1 AND \"Score\" <= 5)"));

            entity.HasOne(r => r.Connection)
                .WithMany(c => c.Ratings)
                .HasForeignKey(r => r.ConnectionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Evaluator)
                .WithMany()
                .HasForeignKey(r => r.EvaluatorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Evaluated)
                .WithMany()
                .HasForeignKey(r => r.EvaluatedId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssignedTag>(entity =>
        {
            entity.HasIndex(a => new { a.EvaluatorId, a.EvaluatedId }).IsUnique();

            entity.HasOne(a => a.Evaluator)
                .WithMany()
                .HasForeignKey(a => a.EvaluatorId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Evaluated)
                .WithMany()
                .HasForeignKey(a => a.EvaluatedId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(a => a.Tag)
                .WithMany(t => t.Assignments)
                .HasForeignKey(a => a.TagId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.SourceConnection)
                .WithMany()
                .HasForeignKey(a => a.SourceConnectionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Penalty>(entity =>
        {
            entity.HasIndex(p => new { p.UserId, p.Type, p.StartsAt });
            entity.HasOne(p => p.User)
                .WithMany(u => u.Penalties)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StoredFile>(entity =>
        {
            entity.Property(f => f.ObjectKey).HasMaxLength(500).IsRequired();
            entity.Property(f => f.OriginalName).HasMaxLength(260).IsRequired();
            entity.Property(f => f.ContentType).HasMaxLength(120).IsRequired();
            entity.HasIndex(f => f.OwnerUserId);
            entity.HasOne(f => f.OwnerUser)
                .WithMany()
                .HasForeignKey(f => f.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasIndex(t => t.UserId);
            entity.HasOne(t => t.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConfigurationEntry>(entity =>
        {
            entity.Property(c => c.Key).HasMaxLength(160).IsRequired();
            entity.Property(c => c.Value).HasMaxLength(2000).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.HasIndex(c => c.Key).IsUnique();
        });

        modelBuilder.Entity<AccountReview>(entity =>
        {
            entity.Property(a => a.Reason).HasMaxLength(500).IsRequired();
            entity.Property(a => a.Notes).HasMaxLength(1000);
            entity.HasIndex(a => new { a.Status, a.CreatedAt });
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.ReviewedByUser)
                .WithMany()
                .HasForeignKey(a => a.ReviewedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(n => n.Title).HasMaxLength(200).IsRequired();
            entity.Property(n => n.Body).HasMaxLength(1000).IsRequired();
            entity.Property(n => n.Link).HasMaxLength(300);
            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailVerificationCode>(entity =>
        {
            entity.Property(c => c.CodeHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(c => new { c.UserId, c.ConsumedAt, c.CreatedAt });
            entity.HasOne(c => c.User)
                .WithMany(u => u.EmailVerificationCodes)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PasswordResetCode>(entity =>
        {
            entity.Property(c => c.CodeHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(c => new { c.UserId, c.ConsumedAt, c.CreatedAt });
            entity.HasOne(c => c.User)
                .WithMany(u => u.PasswordResetCodes)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StudentVerificationCode>(entity =>
        {
            entity.Property(c => c.CodeHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(c => new { c.UserId, c.ConsumedAt, c.CreatedAt });
            entity.HasOne(c => c.User)
                .WithMany(u => u.StudentVerificationCodes)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuotaBalance>(entity =>
        {
            entity.HasIndex(q => q.StudentId).IsUnique();
            entity.HasOne(q => q.Student)
                .WithOne(e => e.QuotaBalance)
                .HasForeignKey<QuotaBalance>(q => q.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuotaConsumption>(entity =>
        {
            entity.HasIndex(q => q.StudentId);
            entity.HasIndex(q => q.ConnectionId)
                .IsUnique()
                .HasFilter("\"ConnectionId\" IS NOT NULL");
            entity.HasOne(q => q.Student)
                .WithMany(e => e.QuotaConsumptions)
                .HasForeignKey(q => q.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(q => q.Connection)
                .WithMany()
                .HasForeignKey(q => q.ConnectionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasIndex(s => s.StudentId).IsUnique();
            entity.Property(s => s.Provider).HasMaxLength(40).IsRequired();
            entity.Property(s => s.ExternalCustomerId).HasMaxLength(200);
            entity.Property(s => s.ExternalSubscriptionId).HasMaxLength(200);
            entity.HasOne(s => s.Student)
                .WithOne(e => e.Subscription)
                .HasForeignKey<Subscription>(s => s.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BillingEvent>(entity =>
        {
            entity.Property(e => e.Provider).HasMaxLength(40).IsRequired();
            entity.Property(e => e.ExternalEventId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Type).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Payload).IsRequired();
            entity.HasIndex(e => new { e.Provider, e.ExternalEventId }).IsUnique();
            entity.HasIndex(e => new { e.Status, e.ReceivedAt });
        });
    }
}
