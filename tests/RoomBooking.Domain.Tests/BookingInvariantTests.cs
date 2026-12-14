using System.Text.Json;
using RoomBooking.Domain.Entities;
using RoomBooking.Domain.Statuses;
using Xunit;

namespace RoomBooking.Domain.Tests;

public class BookingInvariantTests
{
    private static Booking Draft(string currency = "CAD") => Booking.CreateDraftBooking(
        1, new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 4)), new GuestCounts(2, 1), currency);

    private static Booking WithRoom()
    {
        var booking = Draft();
        booking.AddRoom(10, new Money(100, "CAD"));
        return booking;
    }

    // Simulates persistence assigning an identity; production mutation remains private.
    private static void AssignId(Booking booking, int id) =>
        typeof(Booking).GetProperty(nameof(Booking.Id))!.SetValue(booking, id);

    private static void UnchangedAfter<T>(Booking booking, Action action) where T : Exception
    {
        var before = JsonSerializer.Serialize(booking);
        Assert.Throws<T>(action);
        Assert.Equal(before, JsonSerializer.Serialize(booking));
    }

    [Fact]
    public void Draft_requires_valid_guest_dates_counts_and_currency()
    {
        var booking = Draft();
        Assert.Equal(BookingStatusEnum.Draft, booking.Status);
        Assert.Equal(0, booking.Id);
        Assert.Empty(booking.BookingRooms);
        Assert.Equal(new Money(0, "CAD"), booking.TotalPrice);
        Assert.Throws<ArgumentException>(() => Booking.CreateDraftBooking(0, booking.StayDates, booking.GuestDetails));
        Assert.Throws<ArgumentNullException>(() => Booking.CreateDraftBooking(1, null!, booking.GuestDetails));
        Assert.Throws<ArgumentNullException>(() => Booking.CreateDraftBooking(1, booking.StayDates, null!));
        Assert.Throws<ArgumentException>(() => Draft(""));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(1, -1)]
    public void Invalid_guest_counts_are_rejected(int adults, int children) =>
        Assert.Throws<ArgumentException>(() => new GuestCounts(adults, children));

    [Fact]
    public void Nights_follow_calendar_dates_and_reject_same_day_or_reversed_stays()
    {
        var start = new DateTime(2027, 1, 1, 15, 0, 0);
        Assert.Equal(3, new StayDates(start, new DateTime(2027, 1, 4, 10, 0, 0)).Nights);
        Assert.Throws<ArgumentException>(() => new StayDates(start, start.AddHours(1)));
        Assert.Throws<ArgumentException>(() => new StayDates(start, start.AddDays(-1)));
    }

    [Fact]
    public void Lines_are_immutable_and_cannot_be_attached_through_the_public_api()
    {
        foreach (var type in new[] { typeof(BookingRoom), typeof(BookingExtra), typeof(Money) })
        {
            Assert.All(type.GetProperties(), property => Assert.Null(property.SetMethod));
            if (type != typeof(Money))
                Assert.Empty(type.GetConstructors());
        }

        Assert.DoesNotContain(typeof(Booking).GetMethods(), method =>
            method.GetParameters().Any(parameter => parameter.ParameterType == typeof(BookingRoom)
                || parameter.ParameterType == typeof(BookingExtra)));

        var booking = WithRoom();
        booking.AddExtra(20, new Money(5, "CAD"), 2);
        Assert.Throws<NotSupportedException>(() => ((ICollection<BookingRoom>)booking.BookingRooms).Clear());
        Assert.Throws<NotSupportedException>(() => ((ICollection<BookingExtra>)booking.BookingExtras).Clear());
    }

    [Fact]
    public void Unsaved_bookings_own_distinct_lines_even_with_identical_inputs()
    {
        var first = WithRoom();
        var second = WithRoom();
        first.AddExtra(20, new Money(5, "CAD"), 2);
        second.AddExtra(20, new Money(5, "CAD"), 2);
        Assert.Equal(0, first.Id);
        Assert.Equal(0, second.Id);
        Assert.NotSame(first.BookingRooms.Single(), second.BookingRooms.Single());
        Assert.NotSame(first.BookingExtras.Single(), second.BookingExtras.Single());

        AssignId(first, 41);
        AssignId(second, 42);
        Assert.Equal(41, first.BookingRooms.Single().BookingId);
        Assert.Equal(41, first.BookingExtras.Single().BookingId);
        Assert.Equal(42, second.BookingRooms.Single().BookingId);
        first.ChangeExtraQuantity(20, 3);
        first.RemoveRoom(10);
        Assert.Single(second.BookingRooms);
        Assert.Equal(2, second.BookingExtras.Single().Quantity);
        Assert.Equal(new Money(310, "CAD"), second.TotalPrice);
    }

    [Fact]
    public void Quantity_changes_replace_immutable_lines_and_preserve_agreed_price()
    {
        var booking = WithRoom();
        booking.AddExtra(20, new Money(5, "CAD"), 2);
        var original = booking.BookingExtras.Single();
        booking.ChangeExtraQuantity(20, 3);
        Assert.Equal(2, original.Quantity);
        Assert.Equal(new Money(5, "CAD"), booking.BookingExtras.Single().UnitPrice);
        Assert.Equal(3, booking.BookingExtras.Single().Quantity);
        Assert.Equal(new Money(315, "CAD"), booking.TotalPrice);
    }

    [Fact]
    public void Draft_mutations_keep_total_consistent()
    {
        var booking = WithRoom();
        booking.AddRoom(11, new Money(150, "CAD"));
        booking.AddExtra(20, new Money(10, "CAD"), 2);
        Assert.Equal(new Money(770, "CAD"), booking.TotalPrice);
        booking.ChangeStayPeriod(new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 3)));
        Assert.Equal(new Money(520, "CAD"), booking.TotalPrice);
        booking.RemoveRoom(11);
        Assert.Equal(new Money(220, "CAD"), booking.TotalPrice);
        booking.ChangeGuestCounts(new GuestCounts(3, 0));
        Assert.Equal(3, booking.GuestDetails.Adults);
        booking.RemoveExtra(20);
        Assert.Equal(new Money(200, "CAD"), booking.TotalPrice);
    }

    [Fact]
    public void Invalid_adds_changes_and_removals_leave_state_unchanged()
    {
        var booking = WithRoom();
        booking.AddExtra(20, new Money(5, "CAD"), 2);
        UnchangedAfter<InvalidOperationException>(booking, () => booking.AddRoom(10, new Money(50, "CAD")));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.AddExtra(20, new Money(5, "CAD"), 1));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddRoom(0, new Money(50, "CAD")));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddExtra(-1, new Money(5, "CAD"), 1));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddExtra(21, new Money(5, "CAD"), 0));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddExtra(21, new Money(5, "CAD"), -1));
        UnchangedAfter<ArgumentException>(booking, () => booking.ChangeExtraQuantity(20, 0));
        UnchangedAfter<ArgumentException>(booking, () => booking.ChangeExtraQuantity(20, -1));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.RemoveRoom(99));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.RemoveExtra(99));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.ChangeExtraQuantity(99, 2));
        UnchangedAfter<ArgumentNullException>(booking, () => booking.ChangeStayPeriod(null!));
        UnchangedAfter<ArgumentNullException>(booking, () => booking.ChangeGuestCounts(null!));
        UnchangedAfter<ArgumentNullException>(booking, () => booking.AddRoom(12, null!));
        UnchangedAfter<ArgumentNullException>(booking, () => booking.AddExtra(21, null!, 1));
    }

    [Fact]
    public void Arithmetic_overflow_does_not_partially_mutate_booking()
    {
        var booking = WithRoom();
        booking.AddExtra(20, new Money(decimal.MaxValue / 4, "CAD"), 1);
        UnchangedAfter<OverflowException>(booking, () => booking.ChangeExtraQuantity(20, 5));
        UnchangedAfter<OverflowException>(booking, () => booking.AddRoom(11, new Money(decimal.MaxValue, "CAD")));
        UnchangedAfter<OverflowException>(booking, () => booking.AddExtra(21, new Money(decimal.MaxValue, "CAD"), 2));
        var expensive = Draft();
        expensive.AddRoom(10, new Money(decimal.MaxValue / 4, "CAD"));
        UnchangedAfter<OverflowException>(expensive, () => expensive.ChangeStayPeriod(
            new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 10))));
    }

    [Theory]
    [InlineData(BookingStatusEnum.Confirmed)]
    [InlineData(BookingStatusEnum.CheckedIn)]
    [InlineData(BookingStatusEnum.CheckedOut)]
    public void Dates_guests_and_rooms_cannot_change_after_confirmation(BookingStatusEnum status)
    {
        var booking = WithRoom();
        booking.ConfirmBooking();
        if (status is BookingStatusEnum.CheckedIn or BookingStatusEnum.CheckedOut) booking.CheckIn();
        if (status == BookingStatusEnum.CheckedOut) booking.CheckOut();
        UnchangedAfter<InvalidOperationException>(booking, () => booking.ChangeStayPeriod(booking.StayDates));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.ChangeGuestCounts(new GuestCounts(1, 0)));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.AddRoom(11, new Money(10, "CAD")));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.RemoveRoom(10));
        UnchangedAfter<InvalidOperationException>(booking, booking.ConfirmBooking);
    }

    [Fact]
    public void Confirmation_and_lifecycle_reject_invalid_transitions()
    {
        var booking = Draft();
        UnchangedAfter<InvalidOperationException>(booking, booking.ConfirmBooking);
        UnchangedAfter<InvalidOperationException>(booking, booking.CheckIn);
        UnchangedAfter<InvalidOperationException>(booking, booking.CheckOut);
        booking.AddRoom(10, new Money(0, "CAD"));
        booking.ConfirmBooking();
        UnchangedAfter<InvalidOperationException>(booking, booking.CheckOut);
        booking.CheckIn();
        UnchangedAfter<InvalidOperationException>(booking, booking.CheckIn);
        booking.CheckOut();
        UnchangedAfter<InvalidOperationException>(booking, booking.CheckOut);
    }

    [Fact]
    public void Extras_can_change_during_stay_but_not_after_checkout()
    {
        var booking = WithRoom();
        booking.ConfirmBooking();
        booking.AddExtra(20, new Money(5, "CAD"), 1);
        booking.ChangeExtraQuantity(20, 2);
        booking.RemoveExtra(20);
        booking.CheckIn();
        booking.AddExtra(20, new Money(5, "CAD"), 1);
        booking.ChangeExtraQuantity(20, 2);
        booking.RemoveExtra(20);
        booking.AddExtra(20, new Money(5, "CAD"), 1);
        booking.CheckOut();
        UnchangedAfter<InvalidOperationException>(booking, () => booking.AddExtra(21, new Money(5, "CAD"), 1));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.ChangeExtraQuantity(20, 2));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.RemoveExtra(20));
    }

    [Fact]
    public void Currencies_are_normalized_and_mismatches_leave_booking_unchanged()
    {
        var booking = Draft(" cad ");
        Assert.Equal("CAD", booking.TotalPrice.Currency);
        Assert.Equal(new Money(10, "CAD"), new Money(10, "cad"));
        booking.AddRoom(10, new Money(100, "cad"));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddRoom(11, new Money(10, "USD")));
        UnchangedAfter<ArgumentException>(booking, () => booking.AddExtra(20, new Money(10, "USD"), 1));
        var usd = Draft("USD");
        usd.AddRoom(10, new Money(100, "USD"));
        Assert.Equal(new Money(300, "USD"), usd.TotalPrice);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("U$D")]
    public void Malformed_currency_codes_are_rejected(string currency) =>
        Assert.Throws<ArgumentException>(() => new Money(1, currency));

    [Fact]
    public void Total_retains_currency_through_all_recalculations_and_when_empty()
    {
        var booking = Draft("usd");
        Assert.Equal(new Money(0, "USD"), booking.TotalPrice);
        booking.AddRoom(10, new Money(100, "USD"));
        booking.AddExtra(20, new Money(5, "USD"), 2);
        Assert.Equal(new Money(310, "USD"), booking.TotalPrice);
        booking.ChangeStayPeriod(new StayDates(new DateTime(2027, 1, 1), new DateTime(2027, 1, 3)));
        Assert.Equal(new Money(210, "USD"), booking.TotalPrice);
        booking.ChangeExtraQuantity(20, 3);
        Assert.Equal(new Money(215, "USD"), booking.TotalPrice);
        booking.RemoveRoom(10);
        booking.RemoveExtra(20);
        Assert.Equal(new Money(0, "USD"), booking.TotalPrice);
        booking.AddRoom(10, new Money(100, "USD"));
        booking.ConfirmBooking();
        Assert.Equal(new Money(200, "USD"), booking.TotalPrice);
    }

    [Fact]
    public void Money_rejects_negative_charges_but_allows_zero()
    {
        Assert.Throws<ArgumentException>(() => new Money(-1, "CAD"));
        Assert.Throws<ArgumentException>(() => new Money(1, null!));
        Assert.Equal(0m, new Money(0, "CAD").Amount);
    }

    [Fact]
    public void Unassigned_booking_cannot_calculate_settlement()
    {
        var booking = WithRoom();
        var payments = new[] { Payment.Create(new Money(300, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid) };
        UnchangedAfter<InvalidOperationException>(booking, () => booking.GetBalanceDue(payments));
        UnchangedAfter<InvalidOperationException>(booking, () => booking.GetSettlementStatus(payments));
    }

    [Fact]
    public void Settlement_ignores_other_bookings_and_unsuccessful_payments()
    {
        var booking = WithRoom();
        AssignId(booking, 42);
        var payments = new List<Payment>
        {
            Payment.Create(new Money(300, "USD"), new DateTime(2027, 1, 1), 43, PayStatusEnum.Paid),
            Payment.Create(new Money(300, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Authorized),
            Payment.Create(new Money(300, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Failed)
        };
        for (var index = 0; index < payments.Count; index++)
            typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(payments[index], index + 1);
        Assert.Equal(BookingSettlementStatus.Unpaid, booking.GetSettlementStatus(payments));
        var successful = Payment.Create(new Money(100, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid);
        payments.Add(successful);
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(successful, 4);
        Assert.Equal(200m, booking.GetBalanceDue(payments));
        Assert.Equal(BookingSettlementStatus.PartiallyPaid, booking.GetSettlementStatus(payments));
        successful = Payment.Create(new Money(300, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid);
        payments[3] = successful;
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(successful, 4);
        Assert.Equal(BookingSettlementStatus.FullyPaid, booking.GetSettlementStatus(payments));
        booking.ConfirmBooking();
        booking.AddExtra(20, new Money(50, "CAD"), 1);
        Assert.Equal(PayStatusEnum.Paid, successful.Status);
        Assert.Equal(50m, booking.GetBalanceDue(payments));
        Assert.Equal(BookingSettlementStatus.PartiallyPaid, booking.GetSettlementStatus(payments));
        // Replace history snapshots; Payment currently exposes no lifecycle mutation methods.
        payments[3] = Payment.Create(new Money(300, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Refunded);
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(payments[3], 4);
        Assert.Equal(350m, booking.GetBalanceDue(payments));
        payments[3] = Payment.Create(new Money(400, "CAD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid);
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(payments[3], 4);
        Assert.Equal(-50m, booking.GetBalanceDue(payments));
        Assert.Equal(BookingSettlementStatus.FullyPaid, booking.GetSettlementStatus(payments));
        payments[3] = Payment.Create(new Money(400, "USD"), new DateTime(2027, 1, 1), 42, PayStatusEnum.Paid);
        typeof(Payment).GetProperty(nameof(Payment.Id))!.SetValue(payments[3], 4);
        UnchangedAfter<ArgumentException>(booking, () => booking.GetBalanceDue(payments));
        UnchangedAfter<ArgumentException>(booking, () => booking.GetSettlementStatus(payments));
    }
}
