using Puente.Api.Common.Validation;

namespace Puente.Api.Tests;

public class RutValidatorTests
{
    [Theory]
    [InlineData("12345678-5")]
    [InlineData("12.345.678-5")]
    [InlineData("11111111-1")]
    [InlineData("111111111")]
    public void IsValid_AcceptsKnownValidRuts(string rut)
    {
        Assert.True(RutValidator.IsValid(rut));
    }

    [Theory]
    [InlineData("12345678-4")]
    [InlineData("12345678-9")]
    [InlineData("1234567")]
    [InlineData("abcdefgh-1")]
    [InlineData("")]
    [InlineData(null)]
    public void IsValid_RejectsInvalidRuts(string? rut)
    {
        Assert.False(RutValidator.IsValid(rut));
    }

    [Fact]
    public void IsValid_AcceptsRutEndingInK()
    {
        // Build a RUT whose check digit is K so the letter branch is exercised.
        var body = "10000500";
        var dv = RutValidator.CalculateDv(body);
        Assert.Equal('K', dv);
        Assert.True(RutValidator.IsValid($"{body}-{dv}"));
    }

    [Theory]
    [InlineData("12.345.678-5", "123456785")]
    [InlineData(" 12 345 678 k ", "12345678K")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_StripsFormattingAndUppercases(string? input, string expected)
    {
        Assert.Equal(expected, RutValidator.Normalize(input));
    }

    [Fact]
    public void Format_GroupsBodyAndKeepsCheckDigit()
    {
        Assert.Equal("12.345.678-5", RutValidator.Format("123456785"));
    }

    [Fact]
    public void CalculateDv_IsStableForSameBody()
    {
        Assert.Equal(RutValidator.CalculateDv("12345678"), RutValidator.CalculateDv("12345678"));
        Assert.Equal('5', RutValidator.CalculateDv("12345678"));
    }
}
