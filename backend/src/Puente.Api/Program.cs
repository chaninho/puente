using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Puente.Api.BackgroundServices;
using Puente.Api.Common;
using Puente.Api.Data;
using Puente.Api.Data.Entities;
using Puente.Api.Options;
using Puente.Api.Repositories;
using Puente.Api.Seed;
using Puente.Api.Services;
using Puente.Api.Storage;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, _, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<AppOptions>(builder.Configuration.GetSection(AppOptions.SectionName));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection(StripeOptions.SectionName));

// En staging/despliegue, Cors:AllowedOrigins debe contener el origen EXACTO del frontend
// (por ejemplo https://puente.vercel.app, sin "/" final).
// No se puede usar "*" porque la política usa AllowCredentials().
// En desarrollo, appsettings.Development.json solo usa http://localhost:5173.

var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
var allowedOrigins = corsOptions.AllowedOrigins
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length == 0 && builder.Environment.IsDevelopment())
{
    allowedOrigins =
    [
        "http://localhost:5173",
    ];
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    if (allowedOrigins.Length == 0) return;

    policy.WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
}));

var connectionString = builder.Configuration.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Falta ConnectionStrings:Default. Configúrala en appsettings.Development.json o con la variable ConnectionStrings__Default.");
}

builder.Services.AddDbContext<PuenteDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(3)));

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<PuenteDbContext>()
    .AddDefaultTokenProviders()
    .AddSignInManager();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException(
        "Falta Jwt:Key o es demasiado corta (mínimo 32 bytes). Configúrala en appsettings.Development.json o con la variable Jwt__Key.");
}

var emailOptions = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>()
                   ?? new EmailOptions();
var emailProvider = emailOptions.Provider.Trim();

if (!string.Equals(emailProvider, "Log", StringComparison.OrdinalIgnoreCase)
    && !string.Equals(emailProvider, "SendGrid", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Email:Provider debe ser Log o SendGrid.");
}

if (string.Equals(emailProvider, "SendGrid", StringComparison.OrdinalIgnoreCase)
    && string.IsNullOrWhiteSpace(emailOptions.SendGrid.ApiKey))
{
    throw new InvalidOperationException(
        "Falta Email:SendGrid:ApiKey. Configúrala en appsettings.Development.json o con la variable Email__SendGrid__ApiKey.");
}

if (builder.Environment.IsProduction()
    && emailOptions.VerificationRequired
    && !string.Equals(emailProvider, "SendGrid", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "En producción, la verificación de correo exige Email:Provider=SendGrid.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(PolicyNames.Estudiante, policy => policy.RequireRole(RoleNames.Estudiante))
    .AddPolicy(PolicyNames.Empleador, policy => policy.RequireRole(RoleNames.Empleador))
    .AddPolicy(PolicyNames.Administrador, policy => policy.RequireRole(RoleNames.Administrador))
    .AddPolicy(PolicyNames.EstudianteOAdmin, policy => policy.RequireRole(RoleNames.Estudiante, RoleNames.Administrador))
    .AddPolicy(PolicyNames.EmpleadorOAdmin, policy => policy.RequireRole(RoleNames.Empleador, RoleNames.Administrador))
    .AddPolicy(PolicyNames.Autenticado, policy => policy.RequireAuthenticatedUser());

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => string.IsNullOrWhiteSpace(entry.Key) ? "general" : entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Valor inválido."
                        : error.ErrorMessage)
                    .Distinct()
                    .ToArray());

        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Revisa los datos ingresados.",
        };

        return new BadRequestObjectResult(problem);
    };
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Puente API",
        Version = "v1",
        Description = "Intermediación entre estudiantes y empleadores. Usa /api/v1.",
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega aquí el access token obtenido en /api/v1/auth/login.",
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var storageOptions = builder.Configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>()
                      ?? new StorageOptions();

if (string.Equals(storageOptions.Provider, "R2", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IFileStorage, R2FileStorage>();
}
else
{
    builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Render termina TLS en su proxy y reenvía la petición por HTTP interno.
    // Confiamos en las cabeceras del proxy para conservar el esquema original (https).
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ITokenService, TokenService>();

if (string.Equals(emailProvider, "SendGrid", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IEmailSender, SendGridEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
}

builder.Services.AddSingleton<IQuotaService, UnlimitedQuotaService>();
builder.Services.AddSingleton<IPaymentGateway, NullPaymentGateway>();
builder.Services.AddScoped<IConfigurationService, ConfigurationService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IReputationService, ReputationService>();
builder.Services.AddScoped<IGateService, GateService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IStudentVerificationService, StudentVerificationService>();
builder.Services.AddScoped<IOfferService, OfferService>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IProposalService, ProposalService>();
builder.Services.AddScoped<IConnectionService, ConnectionService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<SeedService>();
builder.Services.AddHostedService<DeadlineWorker>();

var app = builder.Build();

if (emailOptions.DemoMode)
{
    app.Logger.LogWarning(
        "Email:DemoMode está activo: los códigos de recuperación se devuelven en la respuesta de la API. " +
        "No usar en un entorno real.");
}

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Puente API v1");
        options.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.MapGet("/", () => Results.Ok(new
{
    name = "Puente API",
    status = "ok",
    documentation = "/swagger",
}));

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedService>();
    await seeder.RunAsync();
}

app.Run();

public partial class Program;
