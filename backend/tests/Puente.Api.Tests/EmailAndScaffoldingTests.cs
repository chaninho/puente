using Puente.Api.Services;

namespace Puente.Api.Tests;

public class EmailTemplatesTests
{
    [Fact]
    public void VerificationCodeTemplateIncludesCodeAndExpiry()
    {
        var content = EmailTemplates.VerificationCode("123456", 10);

        Assert.Contains("123456", content.PlainText);
        Assert.Contains("123456", content.Html);
        Assert.Contains("10 minutos", content.PlainText);
        Assert.Contains("No compartas este código con nadie", content.PlainText);
        Assert.Contains("No compartas este código con nadie", content.Html);
        Assert.Equal("Tu código de verificación de Puente", content.Subject);
    }

    [Fact]
    public void PasswordResetTemplateIncludesCodeAndExpiry()
    {
        var content = EmailTemplates.PasswordResetCode("654321", 10);

        Assert.Contains("654321", content.PlainText);
        Assert.Contains("654321", content.Html);
        Assert.Contains("10 minutos", content.PlainText);
        Assert.Contains("No compartas este código con nadie", content.PlainText);
        Assert.Contains("No compartas este código con nadie", content.Html);
        Assert.Equal("Tu código para restablecer la contraseña de Puente", content.Subject);
    }
}

public class ScaffoldingTests
{
    [Fact]
    public async Task UnlimitedQuotaServiceNeverBlocksOrConsumes()
    {
        IQuotaService quota = new UnlimitedQuotaService();
        var studentId = Guid.NewGuid();

        await quota.EnsureCanConsumeAsync(studentId);
        await quota.ConsumeAsync(studentId, Guid.NewGuid());
        var summary = await quota.GetSummaryAsync(studentId);

        Assert.False(summary.IsEnabled);
        Assert.Null(summary.Balance);
        Assert.NotNull(summary.Message);
    }

    [Fact]
    public async Task NullPaymentGatewayIsDisabled()
    {
        IPaymentGateway gateway = new NullPaymentGateway();

        var result = await gateway.CreateCheckoutSessionAsync(
            new CheckoutSessionRequest(Guid.NewGuid(), "price_123", "/ok", "/cancel"));

        Assert.False(gateway.IsEnabled);
        Assert.False(result.Enabled);
        Assert.Null(result.SessionId);
        Assert.Null(result.Url);
    }
}
