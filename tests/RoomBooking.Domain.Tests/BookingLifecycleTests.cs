using System.Reflection;
using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Statuses;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class BookingLifecycleTests
{
    [Theory]
    [InlineData(BookingStatusEnum.Draft, "Confirm", BookingStatusEnum.Confirmed)]
    [InlineData(BookingStatusEnum.Draft, "CheckIn", null)]
    [InlineData(BookingStatusEnum.Draft, "CheckOut", null)]
    [InlineData(BookingStatusEnum.Confirmed, "Confirm", null)]
    [InlineData(BookingStatusEnum.Confirmed, "CheckIn", BookingStatusEnum.CheckedIn)]
    [InlineData(BookingStatusEnum.Confirmed, "CheckOut", null)]
    [InlineData(BookingStatusEnum.CheckedIn, "Confirm", null)]
    [InlineData(BookingStatusEnum.CheckedIn, "CheckIn", null)]
    [InlineData(BookingStatusEnum.CheckedIn, "CheckOut", BookingStatusEnum.CheckedOut)]
    [InlineData(BookingStatusEnum.CheckedOut, "Confirm", null)]
    [InlineData(BookingStatusEnum.CheckedOut, "CheckIn", null)]
    [InlineData(BookingStatusEnum.CheckedOut, "CheckOut", null)]
    public void Only_documented_transitions_are_permitted(
        BookingStatusEnum initial, string operation, BookingStatusEnum? expected)
    {
        var booking = Draft();
        booking.AddRoom(10, new Money(100, "CAD"));
        if (initial != BookingStatusEnum.Draft) booking.ConfirmBooking();
        if (initial is BookingStatusEnum.CheckedIn or BookingStatusEnum.CheckedOut) booking.CheckIn();
        if (initial == BookingStatusEnum.CheckedOut) booking.CheckOut();
        Assert.Equal(initial, booking.Status);

        Action action = operation switch
        {
            "Confirm" => booking.ConfirmBooking,
            "CheckIn" => booking.CheckIn,
            "CheckOut" => booking.CheckOut,
            _ => throw new ArgumentException("Unknown operation.")
        };
        var before = JsonSerializer.Serialize(booking);
        if (expected is null)
        {
            Assert.Throws<InvalidOperationException>(action);
            Assert.Equal(before, JsonSerializer.Serialize(booking));
        }
        else
        {
            action();
            Assert.Equal(expected.Value, booking.Status);
            Assert.Equal(new Money(300, "CAD"), booking.TotalPrice);
        }
    }

    [Fact]
    public void Confirmation_requires_a_room_and_preserves_draft_on_rejection()
    {
        var booking = Draft();
        var before = JsonSerializer.Serialize(booking);
        Assert.Throws<InvalidOperationException>(booking.ConfirmBooking);
        Assert.Equal(before, JsonSerializer.Serialize(booking));
    }

    [Fact]
    public void Sandbox_operations_do_not_require_payment_or_arrival_time()
    {
        var booking = Draft();
        booking.AddRoom(10, new Money(100, "CAD"));
        booking.ConfirmBooking();
        booking.CheckIn();
        booking.CheckOut();
        Assert.Equal(BookingStatusEnum.CheckedOut, booking.Status);
    }

    [Fact]
    public void Callers_cannot_set_status_or_use_the_generic_transition_helper()
    {
        Assert.True(typeof(Booking).GetProperty(nameof(Booking.Status))!.SetMethod!.IsPrivate);
        Assert.Null(typeof(Booking).GetMethod("ChangeStatus", BindingFlags.Public | BindingFlags.Instance));
    }

    private static Booking Draft() => Booking.CreateDraftBooking(1,
        new StayDates(new DateTime(2099, 1, 1), new DateTime(2099, 1, 4)), new GuestCounts(1, 0));
}
