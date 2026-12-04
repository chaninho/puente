namespace Puente.Api.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Puente";
    public string Audience { get; set; } = "Puente.Client";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Local o R2.</summary>
    public string Provider { get; set; } = "Local";
    public string LocalPath { get; set; } = "App_Data/uploads";
    public R2Options R2 { get; set; } = new();
}

public sealed class R2Options
{
    public string ServiceUrl { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;
    public string Region { get; set; } = "auto";
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; } = true;
    public bool DemoOffers { get; set; } = true;
    public int DemoOfferCount { get; set; } = 1000;
    public string AdminPassword { get; set; } = "Admin1234!";
    public string DemoPassword { get; set; } = "Demo1234!";
}

public sealed class AppOptions
{
    public const string SectionName = "App";

    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>Log (consola, solo desarrollo) o SendGrid.</summary>
    public string Provider { get; set; } = "Log";

    /// <summary>Si es true, estudiantes y empleadores deben verificar su correo con un código.</summary>
    public bool VerificationRequired { get; set; }

    /// <summary>
    /// Solo para la demo: devuelve el código de recuperación en la respuesta para mostrarlo en pantalla.
    /// Nunca debe activarse en un entorno real.
    /// </summary>
    public bool DemoMode { get; set; }

    public int CodeExpiryMinutes { get; set; } = 10;
    public int CodeMaxAttempts { get; set; } = 5;
    public int ResendCooldownSeconds { get; set; } = 60;

    public string FromAddress { get; set; } = "no-reply@puente.cl";
    public string FromName { get; set; } = "Puente";

    public SendGridOptions SendGrid { get; set; } = new();
}

public sealed class SendGridOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.sendgrid.com/v3/mail/send";
}

public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>El prototipo lo mantiene desactivado; no se realizan cobros.</summary>
    public bool Habilitado { get; set; }

    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string PriceSuscripcion { get; set; } = string.Empty;
    public string PricePack { get; set; } = string.Empty;
}
