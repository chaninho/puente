using Puente.Api.Services;

namespace Puente.Api.Tests;

public class SuspiciousNameDetectorTests
{
    [Theory]
    [InlineData("Juaan", "Pérez", false)]
    [InlineData("Juaaan", "Pérez", true)]
    [InlineData("Juan", "Pablo", false)]
    [InlineData("Christopher", "Smith", false)]
    [InlineData("Robert", "Jones", false)]
    [InlineData("Nguyen", "Tran", false)]
    [InlineData("María", "López", false)]
    [InlineData("kjashfdkjhad", "", true)]
    [InlineData("Asdf", "García", true)]
    [InlineData("Qwerty", "García", true)]
    [InlineData("Krzysztof", "Nowak", true)]
    public void DetectsSuspiciousNames(string firstName, string lastName, bool expected)
    {
        var reason = SuspiciousNameDetector.Detect(firstName, lastName, []);

        Assert.Equal(expected, reason is not null);
    }

    [Fact]
    public void DetectsReservedWord()
    {
        var reason = SuspiciousNameDetector.Detect("Test", "Usuario", ["test"]);

        Assert.NotNull(reason);
        Assert.Contains("test", reason);
    }
}
