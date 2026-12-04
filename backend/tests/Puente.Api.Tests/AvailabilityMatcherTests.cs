using Puente.Api.Common;
using Puente.Api.Data.Entities;

namespace Puente.Api.Tests;

public class AvailabilityMatcherTests
{
    [Theory]
    [InlineData(1, 10, 0, 22, 0, 1, 11, 0, 21, 0, true)]
    [InlineData(1, 10, 0, 22, 0, 1, 10, 0, 22, 0, true)]
    [InlineData(1, 10, 0, 22, 0, 1, 9, 0, 21, 0, false)]
    [InlineData(1, 10, 0, 22, 0, 1, 11, 0, 23, 0, false)]
    [InlineData(1, 10, 0, 22, 0, 2, 11, 0, 21, 0, false)]
    public void MatchesOnlyWhenOfferIsContainedInStudentAvailability(
        int studentDay,
        int studentStartHour,
        int studentStartMinute,
        int studentEndHour,
        int studentEndMinute,
        int offerDay,
        int offerStartHour,
        int offerStartMinute,
        int offerEndHour,
        int offerEndMinute,
        bool expected)
    {
        var student = new StudentAvailability
        {
            DayOfWeek = studentDay,
            StartTime = new TimeOnly(studentStartHour, studentStartMinute),
            EndTime = new TimeOnly(studentEndHour, studentEndMinute),
        };

        var offer = new OfferAvailability
        {
            DayOfWeek = offerDay,
            StartTime = new TimeOnly(offerStartHour, offerStartMinute),
            EndTime = new TimeOnly(offerEndHour, offerEndMinute),
        };

        Assert.Equal(expected, AvailabilityMatcher.Matches([student], [offer]));
    }

    [Fact]
    public void OneMatchingBlockIsEnough()
    {
        var student = new StudentAvailability
        {
            DayOfWeek = 1,
            StartTime = new TimeOnly(10, 0),
            EndTime = new TimeOnly(22, 0),
        };

        var offers = new[]
        {
            new OfferAvailability
            {
                DayOfWeek = 1,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(9, 0),
            },
            new OfferAvailability
            {
                DayOfWeek = 1,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(21, 0),
            },
        };

        Assert.True(AvailabilityMatcher.Matches([student], offers));
    }
}
