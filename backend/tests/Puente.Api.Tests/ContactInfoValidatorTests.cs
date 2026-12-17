using Puente.Api.Common.Validation;

namespace Puente.Api.Tests;

public class ContactInfoValidatorTests
{
    [Theory]
    [InlineData("Escríbeme a camila@udec.cl para coordinar")]
    [InlineData("Mi whatsapp es +56 9 1234 5678")]
    [InlineData("Llámalo al 912345678")]
    [InlineData("Revisa https://ejemplo.cl para más info")]
    [InlineData("Sígueme en @camila.rojas")]
    [InlineData("Contáctame por telegram")]
    public void DetectsContactInfo(string value)
    {
        Assert.True(ContactInfoValidator.ContainsContactInfo(value));
    }

    [Theory]
    [InlineData("Apoyo en inventario y atención de público")]
    [InlineData("Estudiante con disponibilidad para trabajos puntuales")]
    [InlineData("UDEC-2026-0451")]
    [InlineData("Café del Biobío SpA")]
    public void AllowsRegularText(string value)
    {
        Assert.False(ContactInfoValidator.ContainsContactInfo(value));
    }
}
