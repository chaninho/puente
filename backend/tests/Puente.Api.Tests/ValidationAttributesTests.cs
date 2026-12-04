using Puente.Api.Common.Validation;

namespace Puente.Api.Tests;

public class ValidationAttributesTests
{
    [Theory]
    [InlineData("+56912345678")]
    [InlineData("+56 9 1234 5678")]
    [InlineData("+569 1234 5678")]
    public void ChileanPhone_AcceptsMobileNumbers(string phone)
    {
        Assert.True(new ChileanPhoneAttribute().IsValid(phone));
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("+56221234567")]
    [InlineData("+5691234567")]
    [InlineData("+569123456789")]
    [InlineData("abc")]
    public void ChileanPhone_RejectsNonMobileNumbers(string phone)
    {
        Assert.False(new ChileanPhoneAttribute().IsValid(phone));
    }

    [Fact]
    public void ChileanPhone_NormalizeKeepsPlusAndDigits()
    {
        Assert.Equal("+56912345678", ChileanPhoneAttribute.Normalize("+56 9 1234-5678"));
    }

    [Fact]
    public void ChileanPhone_AllowsNull()
    {
        Assert.True(new ChileanPhoneAttribute().IsValid(null));
    }

    [Theory]
    [InlineData("Ana")]
    [InlineData("María José")]
    [InlineData("Ñuñoa")]
    public void PersonName_AcceptsLettersAccentsAndSpaces(string name)
    {
        Assert.True(new PersonNameAttribute().IsValid(name));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("Ana123")]
    [InlineData("Ana@mail")]
    [InlineData("  ")]
    [InlineData("NombreDemasiadoLargoParaElLimite")]
    public void PersonName_RejectsInvalidNames(string name)
    {
        Assert.False(new PersonNameAttribute().IsValid(name));
    }

    [Fact]
    public void MustBeTrue_RequiresBooleanTrue()
    {
        var attribute = new MustBeTrueAttribute();
        Assert.True(attribute.IsValid(true));
        Assert.False(attribute.IsValid(false));
        Assert.False(attribute.IsValid(null));
        Assert.False(attribute.IsValid("true"));
    }
}
