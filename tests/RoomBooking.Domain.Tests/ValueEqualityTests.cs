using RoomBooking.Domain.Entities;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class ValueEqualityTests
{
    [Fact]
    public void Guest_counts_with_equal_values_are_equal_across_instances()
    {
        var first = new GuestCounts(2, 1);
        var second = new GuestCounts(2, 1);

        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        Assert.True(first.Equals(second));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(new HashSet<GuestCounts> { first }.Add(second));
    }

    [Theory]
    [InlineData(3, 1)]
    [InlineData(2, 2)]
    public void Changing_either_guest_count_changes_equality(int adults, int children)
    {
        var first = new GuestCounts(2, 1);
        var second = new GuestCounts(adults, children);

        Assert.NotEqual(first, second);
        Assert.False(first.Equals(second));
        Assert.False(first == second);
        Assert.True(first != second);
    }

    [Fact]
    public void Stay_dates_with_equal_values_are_equal_across_instances()
    {
        var first = new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4));
        var second = new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4));

        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        Assert.True(first.Equals(second));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(new HashSet<StayDates> { first }.Add(second));
    }

    [Theory]
    [InlineData(2, 4)]
    [InlineData(1, 5)]
    [InlineData(2, 5)]
    public void Stay_equality_compares_both_dates_not_just_number_of_nights(int checkInDay, int checkOutDay)
    {
        var first = new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4));
        var second = new StayDates(new DateTime(2027, 1, checkInDay), new DateTime(2027, 1, checkOutDay));

        Assert.NotEqual(first, second);
        Assert.False(first.Equals(second));
        Assert.False(first == second);
        Assert.True(first != second);
    }
}
